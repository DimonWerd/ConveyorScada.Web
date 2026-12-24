using ConveyorAutomation.Telemetry;
using Models.Entities;

namespace ConveyorScada.Web.Services
{
    /// <summary>Опис карток виконавчих механізмів на мнемосхемі.</summary>
    public static class ActuatorCatalog
    {
        public static IReadOnlyList<ActuatorView> All { get; } = new List<ActuatorView>
        {
            new ActuatorView { Name = "Охолодження приводу", Topic = ConveyorTopics.CoolingFanState,     Kind = "fan",    X = 14,  Y = 236 },
            new ActuatorView { Name = "Сигнал перевантаження", Topic = ConveyorTopics.OverloadBeaconState, Kind = "beacon", X = 620, Y = 236 },
        };
    }
}
