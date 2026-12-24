using System.Collections.Concurrent;
using System.Text.Json;
using ConveyorAutomation.Devices;
using ConveyorAutomation.Sensors;
using ConveyorAutomation.Systems;
using ConveyorAutomation.Telemetry;
using ConveyorScada.Simulator.Mqtt;

Console.OutputEncoding = System.Text.Encoding.UTF8;

const string BrokerHost = "127.0.0.1";
const int BrokerPort = 1883;
const int DelayMs = 2000;
int cycles = args.Length > 0 ? int.Parse(args[0]) : 0;

var jsonOptions = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };

using var cts = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) =>
{
    e.Cancel = true;
    cts.Cancel();
};
CancellationToken ct = cts.Token;

var motor = new ConveyorMotor("Привід стрічки");
var system = new ConveyorSystem(
    motor,
    new CargoSensor("Датчик вантажу", 0.5),
    new SpeedSensor("Датчик швидкості", motor),
    new MotorTemperatureSensor("Температура приводу", motor),
    new MotorCurrentSensor("Струм приводу", motor));

var sensorConfigs = new[]
{
    new SensorMqttConfig("input-cargo",       system.CargoSensor,       ConveyorTopics.InputCargo,       "bool"),
    new SensorMqttConfig("belt-speed",        system.SpeedSensor,       ConveyorTopics.BeltSpeed,        "m/s"),
    new SensorMqttConfig("motor-temperature", system.TemperatureSensor, ConveyorTopics.MotorTemperature, "C"),
    new SensorMqttConfig("motor-current",     system.CurrentSensor,     ConveyorTopics.MotorCurrent,     "A"),
};

var coolingFan = new CoolingFan();
var overloadBeacon = new OverloadBeacon();
var fanRule = new ActuatorRule("Охолодження приводу", coolingFan, system.TemperatureSensor,
    onLevel: 35, offLevel: 30, onWhenAbove: true);
var beaconRule = new ActuatorRule("Сигнал перевантаження", overloadBeacon, system.CurrentSensor,
    onLevel: 6.1, offLevel: 5.0, onWhenAbove: true);

var actuatorConfigs = new[]
{
    new ActuatorMqttConfig("Охолодження приводу", fanRule, ConveyorTopics.CoolingFanState),
    new ActuatorMqttConfig("Сигнал перевантаження", beaconRule, ConveyorTopics.OverloadBeaconState),
};

var commandQueue = new ConcurrentQueue<(string Topic, string Payload)>();
using var wakeSignal = new SemaphoreSlim(0);

await using var publisher = new MqttPublisher(BrokerHost, BrokerPort);
publisher.CommandReceived += (topic, payload) =>
{
    commandQueue.Enqueue((topic, payload));
    wakeSignal.Release();
};

Console.WriteLine($"Симулятор конвеєра. Брокер: {BrokerHost}:{BrokerPort}. Зупинка: Ctrl+C");

DateTime nextSimTick = DateTime.UtcNow;
int cycle = 0;

while ((cycles == 0 || cycle < cycles) && !ct.IsCancellationRequested)
{
    try
    {
        if (!publisher.IsConnected)
        {
            await publisher.ConnectAndSubscribeAsync(ConveyorTopics.CommandsFilter, ct);
            Console.WriteLine("Підключено до MQTT-брокера та підписано на команди");
        }

        bool stateDirty = false;

        // 1. Обробка команд з вебу (миттєво)
        while (commandQueue.TryDequeue(out var cmd))
        {
            Console.WriteLine($"[CMD] {cmd.Topic} -> {cmd.Payload}");
            try
            {
                if (cmd.Topic == ConveyorTopics.CommandMode)
                {
                    var m = JsonSerializer.Deserialize<ModeCommandMessage>(cmd.Payload, jsonOptions);
                    if (m is not null)
                    {
                        system.AutoMode = m.AutoMode;
                        stateDirty = true;
                        Console.WriteLine($"Режим змінено на: {(system.AutoMode ? "АВТО" : "РУЧНИЙ")}");
                    }
                }
                else if (cmd.Topic == ConveyorTopics.CommandMotor)
                {
                    var m = JsonSerializer.Deserialize<MotorCommandMessage>(cmd.Payload, jsonOptions);
                    switch (m?.Action?.ToLowerInvariant())
                    {
                        case "start":
                            if (!system.AutoMode) system.ManualStart();
                            break;
                        case "stop":
                            if (!system.AutoMode) system.ManualStop();
                            break;
                        case "estop":
                            system.EmergencyStop();
                            break;
                        case "reset":
                            system.ResetEmergency();
                            break;
                    }
                    stateDirty = true;
                }
                else if (cmd.Topic == ConveyorTopics.CommandFan && !system.AutoMode)
                {
                    var m = JsonSerializer.Deserialize<ActuatorCommandMessage>(cmd.Payload, jsonOptions);
                    if (m is not null)
                    {
                        if (m.IsOn) coolingFan.TurnOn(); else coolingFan.TurnOff();
                        await PublishActuatorAsync(actuatorConfigs[0], m.IsOn, "ручне керування оператором");
                    }
                }
                else if (cmd.Topic == ConveyorTopics.CommandBeacon && !system.AutoMode)
                {
                    var m = JsonSerializer.Deserialize<ActuatorCommandMessage>(cmd.Payload, jsonOptions);
                    if (m is not null)
                    {
                        if (m.IsOn) overloadBeacon.TurnOn(); else overloadBeacon.TurnOff();
                        await PublishActuatorAsync(actuatorConfigs[1], m.IsOn, "ручне керування оператором");
                    }
                }
                else if (cmd.Topic == ConveyorTopics.CommandSetpoints)
                {
                    var s = JsonSerializer.Deserialize<SetpointsCommandMessage>(cmd.Payload, jsonOptions);
                    if (s is not null)
                    {
                        if (s.NominalSpeed >= 0.1 && s.NominalSpeed <= ConveyorMotor.MaxSpeed)
                            system.NominalSpeed = Math.Round(s.NominalSpeed, 2);
                        fanRule.UpdateLevels(s.FanOnLevel, s.FanOffLevel);
                        beaconRule.UpdateLevels(s.BeaconOnLevel, s.BeaconOffLevel);
                        stateDirty = true;
                        Console.WriteLine($"Уставки оновлено: V={system.NominalSpeed}, Fan={s.FanOnLevel}/{s.FanOffLevel}, Beacon={s.BeaconOnLevel}/{s.BeaconOffLevel}");
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Помилка розбору команди: {ex.Message}");
            }
        }

        // 2. Періодичний цикл симуляції (кожні 2 с)
        if (DateTime.UtcNow >= nextSimTick)
        {
            cycle++;
            nextSimTick = DateTime.UtcNow.AddMilliseconds(DelayMs);

            system.Update();
            Console.WriteLine();
            Console.WriteLine($"--- Цикл {cycle}: {system.State} ---");

            foreach (var config in sensorConfigs)
            {
                string json = await publisher.PublishReadingAsync(config, ct);
                Console.WriteLine($"{config.Topic} -> {json}");
            }

            if (system.AutoMode)
            {
                foreach (var actuator in actuatorConfigs)
                {
                    string? reason = actuator.Rule.Evaluate();
                    bool isOn = actuator.Rule.Actuator.IsOn;

                    if (reason is not null)
                        Console.WriteLine($"{actuator.Name} turned {(isOn ? "on" : "off")}: {reason}");

                    if (reason is null && actuator.PublishedState == isOn)
                        continue;

                    await PublishActuatorAsync(actuator, isOn, reason ?? "initial state");
                }
            }

            stateDirty = true;
        }

        if (stateDirty)
        {
            var state = new ConveyorStateMessage(
                system.State,
                motor.IsRunning,
                motor.IsEmergencyStopped,
                system.CargoSensor.TotalCargoCount,
                system.AutoMode,
                system.NominalSpeed,
                fanRule.OnLevel,
                fanRule.OffLevel,
                beaconRule.OnLevel,
                beaconRule.OffLevel,
                DateTime.UtcNow);

            string stateJson = await publisher.PublishJsonAsync(ConveyorTopics.State, state, retain: true, ct);
            Console.WriteLine($"{ConveyorTopics.State} -> {stateJson}");
        }

        system.TemperatureSensor.ForcedCooling = coolingFan.IsOn;

        int waitMs = Math.Max(50, (int)(nextSimTick - DateTime.UtcNow).TotalMilliseconds);
        await wakeSignal.WaitAsync(waitMs, ct);
    }
    catch (OperationCanceledException)
    {
        break;
    }
    catch (Exception ex)
    {
        Console.WriteLine($"Брокер недоступний або помилка ({ex.Message}), повтор через 5 с");
        try { await Task.Delay(5000, ct); }
        catch (OperationCanceledException) { break; }
    }
}

Console.WriteLine("Симулятор зупинено.");

async Task PublishActuatorAsync(ActuatorMqttConfig actuator, bool isOn, string reason)
{
    var actuatorMessage = new ActuatorStateMessage(isOn, reason, DateTime.UtcNow);
    string actuatorJson = await publisher.PublishJsonAsync(actuator.Topic, actuatorMessage, retain: true, ct);
    actuator.PublishedState = isOn;
    Console.WriteLine($"Published {actuator.Topic} -> {actuatorJson}");
}