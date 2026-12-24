// теми передаються зі сторінки (Views/Scheme/Index.cshtml), де вони беруться з ConveyorTopics
const T = window.SCHEME_TOPICS;

const svg = document.getElementById('scheme');
const lines = svg.querySelector('.belt-lines');
const boxes = svg.querySelectorAll('.box');
let lastSpeed = 1;

function fmt(reading) {
    return reading ? reading.value.toFixed(2) + ' ' + reading.unit : '—';
}

// записує значення в картку і підсвічує її червоним, якщо перевищено поріг data-max
function setReading(id, reading) {
    const el = document.getElementById(id);
    el.textContent = fmt(reading);
    const card = el.closest('.card');
    card.classList.toggle('alarm', !!reading && reading.value > Number(card.dataset.max));
}

// пороги тривоги приходять із сервера разом із показаннями, тому зміна на сторінці Settings діє без перезавантаження
function setLimit(id, max) {
    if (max !== undefined) {
        document.getElementById(id).closest('.card').dataset.max = max;
    }
}

function setBeltSpeed(speed) {
    const s = Math.round(speed * 10) / 10;       // округлення, щоб анімація не смикалась від шуму
    const running = s > 0.05;
    svg.classList.toggle('stopped', !running);
    if (running && s !== lastSpeed) {
        lastSpeed = s;
        lines.style.animationDuration = (0.57 / s) + 's';
        boxes.forEach(b => b.style.animationDuration = (6 / s) + 's');
    }
}

function render(d) {
    const s = d.sensors || {};

    const cargo = s[T.cargo];
    document.getElementById('vCargo').textContent = cargo ? (cargo.value > 0 ? 'є' : 'немає') : '—';
    document.getElementById('cargoLamp').setAttribute('fill', cargo && cargo.value > 0 ? '#4cc24c' : '#bbb');

    const limits = d.limits || {};
    setLimit('vSpeed', limits[T.speed]);
    setLimit('vTemp', limits[T.temp]);
    setLimit('vCurrent', limits[T.current]);

    setReading('vSpeed', s[T.speed]);
    setReading('vTemp', s[T.temp]);
    setReading('vCurrent', s[T.current]);
    setBeltSpeed(s[T.speed] ? s[T.speed].value : 0);

    const st = d.state;
    const motor = document.getElementById('motor');
    if (st) {
        document.getElementById('vState').textContent = st.state;
        document.getElementById('vTotal').textContent = st.totalCargo;
        motor.setAttribute('fill', st.emergency ? '#d9534f' : (st.motorRunning ? '#5cb85c' : '#999'));
    }

    // зв'язок є, якщо останній стан не старший за 6 секунд
    const link = document.getElementById('link');
    const age = st ? (new Date(d.serverTimeUtc) - new Date(st.measuredAtUtc)) / 1000 : Infinity;
    const ok = age < 6;
    link.textContent = ok ? 'зв\'язок є' : 'зв\'язку немає';
    link.style.background = ok ? '#4cae4c' : '#999';
    if (!ok) setBeltSpeed(0);
}

async function refresh() {
    try {
        const r = await fetch('/Scheme/Current');
        if (r.redirected) {          // сеанс завершився: сервер перенаправив запит на сторінку Login
            window.location.reload();
            return;
        }
        render(await r.json());
    } catch (e) {
        document.getElementById('link').textContent = 'зв\'язку немає';
    }
}

// ---------- виконавчі механізми ----------
function showActuator(a) {
    document.querySelectorAll(`.actuator[data-topic="${a.topic}"]`).forEach(el => {
        el.classList.toggle('on', a.isOn);
        el.classList.toggle('off', !a.isOn);
        el.querySelector('.state').textContent = a.isOn ? 'УВІМК' : 'ВИМК';
        el.title = a.reason;
    });
}

async function refreshActuators() {
    try {
        const res = await fetch('/Scheme/Actuators');
        if (res.redirected) {        // сеанс завершився
            window.location.reload();
            return;
        }
        if (!res.ok) {
            throw new Error(`HTTP ${res.status}`);
        }
        const list = await res.json();
        list.forEach(showActuator);
    } catch (e) {
        console.error('Помилка оновлення механізмів', e);
    }
}

refresh();
refreshActuators();
setInterval(refresh, 1000);
setInterval(refreshActuators, 1000);
