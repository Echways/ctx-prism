const activity = document.querySelector("#activity");
const body = document.querySelector("#activity-body");
const message = document.querySelector("#activity-message");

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

function section(title, columns, items, renderRow, numeric = []) {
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
  sectionEl.setAttribute("role", "region");
  sectionEl.setAttribute("aria-label", title);
  const table = document.createElement("table");
  const thead = document.createElement("thead");
  const headerRow = document.createElement("tr");
  for (const column of columns) {
    const th = document.createElement("th");
    th.scope = "col";
    if (numeric.includes(headerRow.cells.length)) th.className = "number";
    th.textContent = column;
    headerRow.append(th);
  }
  thead.append(headerRow);
  table.setAttribute("aria-label", title);
  table.append(thead);

  const tbody = document.createElement("tbody");
  for (const item of items) {
    const row = document.createElement("tr");
    renderRow(row, item);
    for (const [index, column] of columns.entries()) {
      const label = document.createElement("span");
      label.textContent = column;
      label.setAttribute("aria-hidden", "true");
      if (numeric.includes(index)) row.cells[index].className = "number";
      row.cells[index].prepend(label);
    }
    tbody.append(row);
  }
  table.append(tbody);
  const pageSize = 7;
  if (items.length > pageSize) sectionEl.append(pagination(tbody, pageSize));
  sectionEl.append(table);
  return sectionEl;
}

function pagination(tbody, pageSize) {
  const controls = document.createElement("div");
  controls.className = "pages";
  const range = document.createElement("span");
  range.setAttribute("role", "status");
  let start = 0;
  const previous = document.createElement("button");
  const next = document.createElement("button");
  previous.type = next.type = "button";
  previous.textContent = "Назад";
  next.textContent = "Далее";
  function show(offset) {
    start = offset;
    const end = Math.min(start + pageSize, tbody.rows.length);
    for (const row of tbody.rows) {
      row.hidden = row.sectionRowIndex < start || row.sectionRowIndex >= end;
    }
    range.textContent = `${start + 1}–${end} из ${tbody.rows.length}`;
    previous.disabled = start === 0;
    next.disabled = end === tbody.rows.length;
  }
  previous.onclick = () => {
    show(start - pageSize);
    if (previous.disabled) next.focus();
  };
  next.onclick = () => {
    show(start + pageSize);
    if (next.disabled) previous.focus();
  };
  show(0);
  controls.append(range, previous, next);
  return controls;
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
    (a, b) => new Date(b.lastUsedAt ?? b.createdAt) - new Date(a.lastUsedAt ?? a.createdAt),
  );

  body.append(
    section("Запросы", ["Время", "Метод", "Инструмент", "Длительность", "Результат", "HTTP"], requests, (row, item) => {
      cell(row, time(item.at));
      cell(row, item.method);
      cell(row, item.tool);
      cell(row, item.durationMs == null ? "—" : `${numberFmt.format(item.durationMs)} мс`);
      cell(row, outcome(item.outcome));
      cell(row, item.status || "—");
    }, [3]),
    section("По дням", ["День", "Вызовы", "Вызовы инструментов", "Ошибки", "Отказы"], days, (row, item) => {
      cell(row, item.day);
      cell(row, numberFmt.format(item.calls ?? 0));
      cell(row, numberFmt.format(item.toolCalls ?? 0));
      cell(row, numberFmt.format(item.errors ?? 0));
      cell(row, numberFmt.format(item.refused ?? 0));
    }, [1, 2, 3, 4]),
    section("Активные устройства", ["Устройство", "Создано", "Последнее использование"], devices, (row, item) => {
      cell(row, item.name);
      cell(row, time(item.createdAt));
      cell(row, time(item.lastUsedAt));
    }),
  );
}

async function loadActivity() {
  if (!activity.open || activity.dataset.loaded === "true") return;
  activity.dataset.loaded = "true";
  const controller = new AbortController();
  const timeout = setTimeout(() => controller.abort(), 15000);

  if (body.contains(document.activeElement)) activity.querySelector("summary").focus();
  body.replaceChildren();
  message.textContent = "Загрузка истории…";

  try {
    const response = await fetch(activity.dataset.url, {
      method: "GET",
      credentials: "same-origin",
      headers: { Accept: "application/json" },
      signal: controller.signal,
    });

    if ([401, 403, 404].includes(response.status)) {
      message.textContent = response.status === 404
        ? "Для просмотра истории обновите ctx-ui."
        : "Сессия истекла или доступ отозван. Войдите заново.";
      return;
    }

    if (!response.ok) throw new Error(`HTTP ${response.status}`);
    render(await response.json());
    message.textContent = "История загружена.";
    message.classList.add("sr-only");
  } catch {
    activity.dataset.loaded = "false";
    body.replaceChildren();

    message.textContent = "Не удалось загрузить историю. Попробуйте ещё раз.";

    const retry = document.createElement("button");
    retry.type = "button";
    retry.textContent = "Повторить";
    retry.addEventListener("click", loadActivity, { once: true });

    body.append(retry);
  } finally {
    clearTimeout(timeout);
  }
}

activity?.addEventListener("toggle", loadActivity);
if (activity?.open) void loadActivity();
