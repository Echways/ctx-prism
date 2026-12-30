const activity = document.querySelector("#activity");
const body = document.querySelector("#activity-body");

const dateFmt = new Intl.DateTimeFormat("ru-RU", {
  timeZone: "UTC",
  dateStyle: "short",
  timeStyle: "short",
});
const numberFmt = new Intl.NumberFormat("ru-RU");

function cell(row, value) {
  const td = document.createElement("td");
  td.textContent = value == null || value === "" ? "—" : String(value);
  row.append(td);
}

function section(title, columns, items, renderRow) {
  const sectionEl = document.createElement("div");
  const heading = document.createElement("h3");
  heading.textContent = title;
  sectionEl.append(heading);

  if (!items.length) {
    const empty = document.createElement("p");
    empty.textContent = "Нет записей";
    sectionEl.append(empty);
    return sectionEl;
  }
  const table = document.createElement("table");
  const thead = document.createElement("thead");
  const headerRow = document.createElement("tr");
  for (const column of columns) {
    const th = document.createElement("th");
    th.scope = "col";
    th.textContent = column;
    headerRow.append(th);
  }
  thead.append(headerRow);
  table.append(thead);

  const tbody = document.createElement("tbody");
  for (const item of items) {
    const row = document.createElement("tr");
    renderRow(row, item);
    tbody.append(row);
  }
  table.append(tbody);
  sectionEl.append(table);
  return sectionEl;
}

function time(value) {
  if (!value) return "—";
  const date = new Date(value);
  return Number.isNaN(date.getTime()) ? "—" : `${dateFmt.format(date)} UTC`;
}

function outcome(value) {
  const labels = {
    ToolSucceeded: "Успешно",
    ToolError: "Ошибка инструмента",
    RpcError: "Ошибка RPC",
    ToolUnconfirmed: "Результат не подтверждён",
    Ok: "Обработано",
    UpstreamRejected: "Сервер отклонил запрос",
    UpstreamFailed: "Ошибка сервера",
    ClientAborted: "Прервано клиентом",
    QuotaExhausted: "Квота исчерпана",
    RateLimited: "Лимит частоты",
    ConcurrencyLimited: "Лимит параллельных запросов",
    BodyTooLarge: "Слишком большой запрос",
    NotJsonRpc: "Некорректный запрос",
  };
  return labels[value] ?? (value || "—");
}

function render(data) {
  body.replaceChildren();

  const requests = [...(data.requests ?? [])].sort(
    (a, b) => new Date(b.at) - new Date(a.at),
  );
  const days = [...(data.days ?? [])].sort(
    (a, b) => new Date(b.day) - new Date(a.day),
  );
  const devices = [...(data.devices ?? [])].sort(
    (a, b) => new Date(b.lastUsedAt) - new Date(a.lastUsedAt),
  );

  body.append(
    section("Запросы", ["Время", "Метод", "Инструмент", "Длительность", "Результат", "HTTP"], requests, (row, item) => {
      cell(row, time(item.at));
      cell(row, item.method);
      cell(row, item.tool);
      cell(row, item.durationMs == null ? "—" : `${numberFmt.format(item.durationMs)} мс`);
      cell(row, outcome(item.outcome));
      cell(row, item.status || "—");
    }),
    section("По дням", ["День", "Вызовы", "Вызовы инструментов", "Ошибки", "Отказы"], days, (row, item) => {
      cell(row, item.day);
      cell(row, numberFmt.format(item.calls ?? 0));
      cell(row, numberFmt.format(item.toolCalls ?? 0));
      cell(row, numberFmt.format(item.errors ?? 0));
      cell(row, numberFmt.format(item.refused ?? 0));
    }),
    section("Активные устройства", ["Устройство", "Создано", "Последнее использование"], devices, (row, item) => {
      cell(row, item.name);
      cell(row, time(item.createdAt));
      cell(row, time(item.lastUsedAt));
    }),
  );
}

activity?.addEventListener("toggle", async () => {
  if (!activity.open || activity.dataset.loaded === "true") return;
  activity.dataset.loaded = "true";

  try {
    const response = await fetch(activity.dataset.url, {
      method: "GET",
      credentials: "same-origin",
      headers: { Accept: "application/json" },
    });
    if ([401, 403, 404].includes(response.status)) {
      body.textContent = response.status === 404
        ? "Для просмотра истории обновите ctx-ui."
        : "Сессия истекла или доступ отозван. Войдите заново.";
      return;
    }
    if (!response.ok) throw new Error(`HTTP ${response.status}`);
    render(await response.json());
  } catch {
    body.replaceChildren();
    const message = document.createElement("p");
    message.textContent = "Не удалось загрузить историю. Закройте и откройте раздел ещё раз.";
    body.append(message);
    activity.dataset.loaded = "false";
  }
});
