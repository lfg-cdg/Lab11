// Клиент чата: подключение к хабу /chathub через JavaScript-библиотеку SignalR (wwwroot/lib/microsoft-signalr)
const DEFAULT_ROOM = "Общий";
const ROOMS = [DEFAULT_ROOM, "Товары", "Маршруты"];

let connection = null;
let ui = null;
let me = { id: null, name: "", room: DEFAULT_ROOM };
let users = [];
let pmTarget = null; // { id, name } — кому пишем лично

export function init(root) {
    const el = name => root.querySelector(`[data-el="${name}"]`);
    ui = {
        status: el("status"), reconnect: el("reconnect"), login: el("login"), name: el("name"), main: el("main"),
        rooms: el("rooms"), roomForm: el("room-form"), roomInput: el("room-input"), roomTitle: el("room-title"),
        me: el("me"), messages: el("messages"), sendForm: el("send-form"), text: el("text"),
        pm: el("pm"), pmName: el("pm-name"), pmCancel: el("pm-cancel"),
        users: el("users"), onlineCount: el("online-count"), events: el("events"), logout: el("logout")
    };

    // Имя и комната запоминаются для вкладки: Blazor перезагружает страницу после перезапуска сервера,
    // и чат должен сам войти обратно в ту же комнату
    const saved = load();
    ui.name.value = saved.name ?? "";

    ui.login.addEventListener("submit", e => { e.preventDefault(); connect(ui.name.value.trim()); });
    ui.sendForm.addEventListener("submit", e => { e.preventDefault(); send(); });
    ui.roomForm.addEventListener("submit", e => {
        e.preventDefault();
        joinRoom(ui.roomInput.value);
        ui.roomInput.value = "";
    });
    ui.pmCancel.addEventListener("click", () => setPm(null));
    ui.logout.addEventListener("click", () => { save({ auto: false }); disconnect(); });
    ui.reconnect.addEventListener("click", () => connect(me.name));

    setStatus("offline");
    if (saved.auto && saved.name) connect(saved.name, saved.room);
    else ui.name.focus();
}

export async function dispose() {
    await disconnect();
    ui = null;
}

async function connect(name, room = DEFAULT_ROOM) {
    if (!name) { ui.name.focus(); return; }

    await disconnect();
    me = { id: null, name, room: DEFAULT_ROOM };

    const conn = new signalR.HubConnectionBuilder()
        .withUrl("/chathub?user=" + encodeURIComponent(name))
        // При обрыве — повторные попытки через 0, 2, 5, 10 и 20 секунд
        .withAutomaticReconnect([0, 2000, 5000, 10000, 20000])
        .configureLogging(signalR.LogLevel.Information)
        .build();
    connection = conn;

    // Обработчики старого соединения (после выхода или повторного входа) игнорируем
    const live = handler => (...args) => { if (conn === connection && ui) handler(...args); };

    // Методы, которые вызывает сервер (интерфейс IChatClient)
    conn.on("Welcome", live(user => {
        me.id = user.connectionId;
        me.name = user.name;
        ui.me.textContent = user.name;
    }));
    conn.on("RoomHistory", live((room, messages) => {
        ui.roomTitle.textContent = room;
        ui.messages.replaceChildren();
        messages.forEach(addMessage);
        if (messages.length === 0) addSystem("В комнате пока нет сообщений.");
    }));
    conn.on("ReceiveMessage", live(addMessage));
    conn.on("ReceivePrivate", live(addMessage));
    conn.on("UserJoined", live((room, user) => addSystem(`${user} входит в комнату`)));
    conn.on("UserLeft", live((room, user) => addSystem(`${user} покидает комнату`)));
    conn.on("UserConnected", live(user => addEvent("Чат", `${user} — в сети`)));
    conn.on("UserDisconnected", live(user => addEvent("Чат", `${user} — не в сети`)));
    conn.on("OnlineUsers", live(renderUsers));
    conn.on("Notify", live(e => addEvent(e.source, e.text, e.at)));

    // Состояние соединения
    conn.onreconnecting(live(() => setStatus("reconnecting")));
    conn.onreconnected(live(async () => {
        setStatus("online");
        addSystem("Соединение восстановлено.");
        // Новое соединение сервер помещает в общую комнату — возвращаемся в свою
        if (me.room !== DEFAULT_ROOM) await joinRoom(me.room);
    }));
    conn.onclose(live(() => {
        setStatus("lost");
        addSystem("Соединение с сервером потеряно.", true);
    }));

    setStatus("connecting");
    try {
        await conn.start();
        if (conn !== connection) return;
        setStatus("online");
        save({ name, room, auto: true });
        if (room && room !== DEFAULT_ROOM) await joinRoom(room);
    } catch (err) {
        if (conn !== connection) return;
        connection = null;
        setStatus("offline");
        alert("Не удалось подключиться к чату: " + errorText(err));
    }
}

async function disconnect() {
    const conn = connection;
    connection = null;
    if (conn) await conn.stop();
    if (ui) {
        setPm(null);
        setStatus("offline");
    }
}

async function send() {
    const text = ui.text.value.trim();
    if (!text || !connection) return;
    try {
        if (pmTarget) await connection.invoke("SendPrivate", pmTarget.id, text);
        else await connection.invoke("SendMessage", text);
        ui.text.value = "";
    } catch (err) {
        addSystem(errorText(err), true);
    }
    ui.text.focus();
}

async function joinRoom(room) {
    room = room.trim();
    if (!room || !connection) return;
    try {
        // invoke возвращает результат серверного метода JoinRoom
        me.room = await connection.invoke("JoinRoom", room);
        save({ room: me.room });
        renderRooms();
    } catch (err) {
        addSystem(errorText(err), true);
    }
}

function load() {
    try { return JSON.parse(sessionStorage.getItem("chat") ?? "{}"); } catch { return {}; }
}

function save(values) {
    try { sessionStorage.setItem("chat", JSON.stringify({ ...load(), ...values })); } catch { }
}

function setStatus(state) {
    const states = {
        offline: ["не подключено", "secondary"],
        connecting: ["подключение…", "secondary"],
        online: ["подключено", "success"],
        reconnecting: ["переподключение…", "warning"],
        lost: ["соединение потеряно", "danger"]
    };
    const [text, color] = states[state];
    ui.status.textContent = text;
    ui.status.className = `badge text-bg-${color}`;

    ui.login.hidden = state !== "offline";
    ui.main.hidden = state === "offline";
    ui.reconnect.hidden = state !== "lost";
    ui.text.disabled = state !== "online";
    if (state === "offline") { users = []; renderUsers([]); }
}

function setPm(target) {
    pmTarget = target;
    ui.pm.hidden = !target;
    ui.pmName.textContent = target?.name ?? "";
    if (target) ui.text.focus();
}

function renderRooms() {
    const names = [...new Set([...ROOMS, ...users.map(u => u.room), me.room])];
    ui.rooms.replaceChildren(...names.map(room => {
        const count = users.filter(u => u.room === room).length;
        const button = document.createElement("button");
        button.type = "button";
        button.className = "list-group-item list-group-item-action d-flex justify-content-between"
            + (room === me.room ? " active" : "");
        button.append(text(room), badge(count, room === me.room ? "light" : "secondary"));
        button.addEventListener("click", () => joinRoom(room));
        return button;
    }));
}

function renderUsers(list) {
    users = list;
    ui.onlineCount.textContent = list.length;
    ui.users.replaceChildren(...list.map(u => {
        const li = document.createElement("li");
        li.className = "list-group-item d-flex justify-content-between align-items-center";

        const info = document.createElement("div");
        const name = document.createElement("div");
        name.textContent = u.connectionId === me.id ? `${u.name} (вы)` : u.name;
        const details = document.createElement("div");
        details.className = "small text-muted";
        details.textContent = `${u.room} · ${u.transport}`;
        info.append(name, details);
        li.append(info);

        if (u.connectionId !== me.id) {
            const pm = document.createElement("button");
            pm.type = "button";
            pm.className = "btn btn-sm btn-outline-primary";
            pm.textContent = "Лично";
            pm.title = "Написать личное сообщение";
            pm.addEventListener("click", () => setPm({ id: u.connectionId, name: u.name }));
            li.append(pm);
        }
        return li;
    }));

    // Собеседник для личного сообщения ушёл
    if (pmTarget && !list.some(u => u.connectionId === pmTarget.id)) {
        addSystem(`${pmTarget.name} уже не в сети — личное сообщение отменено.`);
        setPm(null);
    }
    renderRooms();
}

function addMessage(m) {
    const li = document.createElement("li");
    li.className = "chat-message";

    if (m.kind === "system") {
        li.classList.add("chat-message-system");
        li.append(time(m.sentAt), text(m.text));
    } else {
        if (m.fromId === me.id) li.classList.add("chat-message-own");
        if (m.kind === "private") li.classList.add("chat-message-private");

        const from = document.createElement("strong");
        from.textContent = m.kind === "private"
            ? (m.fromId === me.id ? `лично → ${m.to}` : `${m.from} (лично)`)
            : m.from;
        li.append(time(m.sentAt), from, text(": " + m.text));
    }
    append(ui.messages, li);
}

function addSystem(message, isError = false) {
    const li = document.createElement("li");
    li.className = "chat-message chat-message-system" + (isError ? " text-danger" : "");
    li.append(time(new Date()), text(message));
    append(ui.messages, li);
}

function addEvent(source, message, at = new Date()) {
    const li = document.createElement("li");
    li.className = "chat-event";
    const src = document.createElement("strong");
    src.textContent = source + ": ";
    li.append(time(at), src, text(message));
    ui.events.prepend(li);
    while (ui.events.children.length > 20) ui.events.lastChild.remove();
}

function append(list, li) {
    list.append(li);
    list.scrollTop = list.scrollHeight;
}

function time(value) {
    const span = document.createElement("span");
    span.className = "text-muted me-2";
    span.textContent = new Date(value).toLocaleTimeString("ru-RU");
    return span;
}

function text(value) {
    return document.createTextNode(value);
}

function badge(value, color) {
    const span = document.createElement("span");
    span.className = `badge rounded-pill text-bg-${color}`;
    span.textContent = value;
    return span;
}

// Из ошибки сервера «… HubException: текст» оставляем только текст
function errorText(err) {
    const message = String(err?.message ?? err);
    const i = message.indexOf("HubException: ");
    return i >= 0 ? message.slice(i + "HubException: ".length) : message;
}
