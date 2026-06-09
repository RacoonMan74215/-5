const state = {
    categories: [],
    todos: [],
    user: null
};

const priorityNames = ["Низкий", "Обычный", "Высокий"];

document.addEventListener("DOMContentLoaded", () => {
    byId("login-form").addEventListener("submit", login);
    byId("register-form").addEventListener("submit", register);
    byId("logout-button").addEventListener("click", logout);
    byId("category-form").addEventListener("submit", saveCategory);
    byId("reset-category").addEventListener("click", resetCategoryForm);
    byId("todo-form").addEventListener("submit", saveTodo);
    byId("reset-todo").addEventListener("click", resetTodoForm);

    ["search", "filter-status", "filter-due", "filter-category"].forEach(id => {
        byId(id).addEventListener("input", loadTodos);
    });

    bootstrap();
});

async function bootstrap() {
    try {
        state.user = await request("/api/account/me");
        showApp();
        await loadAll();
    } catch {
        showAuth();
    }
}

async function register(event) {
    event.preventDefault();
    const email = byId("register-email").value.trim();
    const password = byId("register-password").value;

    await request("/register", {
        method: "POST",
        body: JSON.stringify({ email, password })
    });

    byId("login-email").value = email;
    byId("login-password").value = password;
    showToast("Аккаунт создан. Выполняю вход...");
    await login(event);
}

async function login(event) {
    event.preventDefault();
    const email = byId("login-email").value.trim() || byId("register-email").value.trim();
    const password = byId("login-password").value || byId("register-password").value;

    await request("/login?useCookies=true", {
        method: "POST",
        body: JSON.stringify({ email, password })
    });

    await bootstrap();
}

async function logout() {
    await request("/api/account/logout", { method: "POST" });
    state.user = null;
    showAuth();
}

async function loadAll() {
    await loadCategories();
    await loadTodos();
    await loadStats();
}

async function loadCategories() {
    state.categories = await request("/api/categories");
    renderCategories();
    renderCategorySelects();
}

async function loadTodos() {
    const params = new URLSearchParams();
    const search = byId("search").value.trim();
    const status = byId("filter-status").value;
    const due = byId("filter-due").value;
    const categoryId = byId("filter-category").value;

    if (search) params.set("search", search);
    if (status) params.set("isComplete", status);
    if (due) params.set("due", due);
    if (categoryId) params.set("categoryId", categoryId);

    state.todos = await request(`/api/todoitems?${params}`);
    renderTodos();
    await loadStats();
}

async function loadStats() {
    const stats = await request("/api/todoitems/stats");
    const labels = [
        ["Всего", stats.total],
        ["Активные", stats.active],
        ["Выполнены", stats.completed],
        ["Просрочены", stats.overdue],
        ["Сегодня", stats.dueToday]
    ];

    byId("stats").innerHTML = labels
        .map(([label, value]) => `<article class="stat-card"><span class="muted">${label}</span><strong>${value}</strong></article>`)
        .join("");
}

async function saveCategory(event) {
    event.preventDefault();
    const id = byId("category-id").value;
    const dto = {
        id: Number(id || 0),
        name: byId("category-name").value.trim(),
        color: byId("category-color").value
    };

    await request(id ? `/api/categories/${id}` : "/api/categories", {
        method: id ? "PUT" : "POST",
        body: JSON.stringify(dto)
    });

    resetCategoryForm();
    await loadAll();
}

async function deleteCategory(id) {
    if (!confirm("Удалить категорию? Дела останутся без категории.")) return;
    await request(`/api/categories/${id}`, { method: "DELETE" });
    await loadAll();
}

async function saveTodo(event) {
    event.preventDefault();
    const id = byId("todo-id").value;
    const dto = {
        id: Number(id || 0),
        name: byId("todo-name").value.trim(),
        notes: byId("todo-notes").value.trim() || null,
        isComplete: byId("todo-complete").checked,
        priority: Number(byId("todo-priority").value),
        dueDate: byId("todo-due").value || null,
        categoryId: byId("todo-category").value ? Number(byId("todo-category").value) : null
    };

    await request(id ? `/api/todoitems/${id}` : "/api/todoitems", {
        method: id ? "PUT" : "POST",
        body: JSON.stringify(dto)
    });

    resetTodoForm();
    await loadTodos();
}

async function toggleTodo(id, isComplete) {
    await request(`/api/todoitems/${id}/complete`, {
        method: "PATCH",
        body: JSON.stringify({ isComplete })
    });
    await loadTodos();
}

async function deleteTodo(id) {
    if (!confirm("Удалить дело?")) return;
    await request(`/api/todoitems/${id}`, { method: "DELETE" });
    await loadTodos();
}

function editCategory(id) {
    const category = state.categories.find(item => item.id === id);
    byId("category-id").value = category.id;
    byId("category-name").value = category.name;
    byId("category-color").value = category.color;
}

function editTodo(id) {
    const todo = state.todos.find(item => item.id === id);
    byId("todo-id").value = todo.id;
    byId("todo-name").value = todo.name;
    byId("todo-notes").value = todo.notes || "";
    byId("todo-priority").value = String(todo.priority);
    byId("todo-due").value = todo.dueDate || "";
    byId("todo-category").value = todo.categoryId || "";
    byId("todo-complete").checked = todo.isComplete;
    byId("todo-name").focus();
}

function renderCategories() {
    byId("categories").innerHTML = state.categories.map(category => `
        <article class="category-row">
            <div class="todo-meta">
                <span class="color-dot" style="background:${escapeHtml(category.color)}"></span>
                <strong>${escapeHtml(category.name)}</strong>
                <span class="pill">${category.activeCount} активн.</span>
                <span class="pill">${category.completedCount} готово</span>
            </div>
            <div class="category-actions">
                <button class="secondary-button" onclick="editCategory(${category.id})">Изм.</button>
                <button class="danger" onclick="deleteCategory(${category.id})">Удалить</button>
            </div>
        </article>
    `).join("");
}

function renderCategorySelects() {
    const options = ['<option value="">Без категории</option>']
        .concat(state.categories.map(category => `<option value="${category.id}">${escapeHtml(category.name)}</option>`))
        .join("");
    byId("todo-category").innerHTML = options;
    byId("filter-category").innerHTML = '<option value="">Все категории</option>' + options.replace('<option value="">Без категории</option>', "");
}

function renderTodos() {
    if (state.todos.length === 0) {
        byId("todos").innerHTML = '<div class="panel muted">Нет дел по выбранным условиям.</div>';
        return;
    }

    byId("todos").innerHTML = state.todos.map(todo => {
        const dueClass = isOverdue(todo) ? " overdue" : "";
        const priorityClass = todo.priority === 2 ? " high" : todo.priority === 0 ? " low" : "";
        const category = todo.categoryName
            ? `<span class="pill"><span class="color-dot" style="background:${escapeHtml(todo.categoryColor)}"></span>${escapeHtml(todo.categoryName)}</span>`
            : "";

        return `
            <article class="todo-card ${todo.isComplete ? "completed" : ""}">
                <div class="todo-main">
                    <h3>${escapeHtml(todo.name)}</h3>
                    <div class="todo-meta">
                        <span class="pill${priorityClass}">${priorityNames[todo.priority]}</span>
                        ${todo.dueDate ? `<span class="pill${dueClass}">Срок: ${formatDate(todo.dueDate)}</span>` : '<span class="pill">Без срока</span>'}
                        ${category}
                    </div>
                    ${todo.notes ? `<p class="muted">${escapeHtml(todo.notes)}</p>` : ""}
                </div>
                <div class="todo-actions">
                    <label class="checkline"><input type="checkbox" ${todo.isComplete ? "checked" : ""} onchange="toggleTodo(${todo.id}, this.checked)"> Готово</label>
                    <button class="secondary-button" onclick="editTodo(${todo.id})">Изм.</button>
                    <button class="danger" onclick="deleteTodo(${todo.id})">Удалить</button>
                </div>
            </article>
        `;
    }).join("");
}

function resetCategoryForm() {
    byId("category-id").value = "";
    byId("category-name").value = "";
    byId("category-color").value = "#2563eb";
}

function resetTodoForm() {
    byId("todo-id").value = "";
    byId("todo-name").value = "";
    byId("todo-notes").value = "";
    byId("todo-priority").value = "1";
    byId("todo-due").value = "";
    byId("todo-category").value = "";
    byId("todo-complete").checked = false;
}

async function request(url, options = {}) {
    const response = await fetch(url, {
        credentials: "include",
        headers: {
            "Accept": "application/json",
            "Content-Type": "application/json",
            ...(options.headers || {})
        },
        ...options
    });

    if (!response.ok) {
        const message = await response.text();
        showToast(message || `Ошибка ${response.status}`);
        throw new Error(message || response.statusText);
    }

    if (response.status === 204) {
        return null;
    }

    const contentType = response.headers.get("content-type") || "";
    return contentType.includes("application/json") ? response.json() : response.text();
}

function showApp() {
    byId("auth-view").classList.add("hidden");
    byId("app-view").classList.remove("hidden");
    byId("user-email").textContent = state.user?.email || "";
}

function showAuth() {
    byId("app-view").classList.add("hidden");
    byId("auth-view").classList.remove("hidden");
}

function showToast(message) {
    const toast = byId("toast");
    toast.textContent = message;
    toast.classList.remove("hidden");
    setTimeout(() => toast.classList.add("hidden"), 3600);
}

function byId(id) {
    return document.getElementById(id);
}

function formatDate(value) {
    return new Date(`${value}T00:00:00`).toLocaleDateString("ru-RU");
}

function isOverdue(todo) {
    if (!todo.dueDate || todo.isComplete) return false;
    const today = new Date();
    today.setHours(0, 0, 0, 0);
    return new Date(`${todo.dueDate}T00:00:00`) < today;
}

function escapeHtml(value) {
    return String(value ?? "")
        .replaceAll("&", "&amp;")
        .replaceAll("<", "&lt;")
        .replaceAll(">", "&gt;")
        .replaceAll('"', "&quot;")
        .replaceAll("'", "&#039;");
}
