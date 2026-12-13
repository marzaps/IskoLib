/* ==========================================================================
   admin-data.js  |  IskoLib
   ==========================================================================

   Students, time-in logs, borrowings and books come from the database through
   the Admin-only API (/api/...). Those functions are asynchronous, so call
   them with `await`.

   Purposes and messages below are still a TEMPORARY stand-in that uses the
   browser's localStorage.

   DATA SHAPES THE FRONTEND EXPECTS

   Student (returned by GET /api/students):
     { libraryId, name, studentNumber, college, program, yearSection, email }

   Time-in log:   { id, libraryId, name, purpose, timeIn }
   Borrowing:     { id, libraryId, name, book, isbn,
                    dateBorrowed, dueDate, returnedDate }
                  status is derived: "returned" | "overdue" | "borrowed"
   Message:       { id, type, message, studentName, studentNumber,
                    createdAt, status, reply }

   All dates are ISO strings (e.g. "2026-12-08T09:30:00.000Z").
   ========================================================================== */

const STORAGE_KEYS = {
    purposes:   "iskolib_purposes",
    messages:   "iskolib_messages"
};

function admRead(key) {
    try {
        return JSON.parse(localStorage.getItem(key) || "[]");
    } catch (e) {
        return [];
    }
}

function admWrite(key, value) {
    localStorage.setItem(key, JSON.stringify(value));
}

function admTime(value) {
    return value ? new Date(value).getTime() : 0;
}

function admSameDay(a, b) {
    return new Date(a).toDateString() === new Date(b).toDateString();
}

function admId() {
    return Date.now().toString(36) + Math.random().toString(36).slice(2, 6);
}

/* Sends a request to the Admin API and returns the JSON result */
async function admFetch(url, options = {}) {
    const response = await fetch(url, {
        ...options,
        credentials: "same-origin",
        headers: { "Accept": "application/json", ...options.headers }
    });

    // Not logged in (or the login expired)
    if (response.status === 401) {
        window.location.href = "/Account/Login";
    }

    if (!response.ok) {
        const body = await response.json().catch(() => null);
        const firstError = body && body.errors && Object.values(body.errors)[0];
        throw new Error(
            (body && body.message) ||
            (firstError && firstError[0]) ||
            "Request failed (HTTP " + response.status + ")"
        );
    }

    return response.status === 204 ? null : response.json();
}

/* Students */
function getStudents() {
    return admFetch("/api/students");
}

async function findStudent(libraryId) {
    const students = await getStudents();
    return students.find(s => s.libraryId === libraryId) || null;
}

/* Time-in Logs*/
function getTimeInLogs() {
    return admFetch("/api/timein-logs");
}

function getPurposes() {
    const saved = admRead(STORAGE_KEYS.purposes);
    return saved.length ? saved : ["Study", "Research", "Borrow/Return"];
}

function savePurposes(list) {
    admWrite(STORAGE_KEYS.purposes, list);
}

/* Books */
function getBooks() {
    return admFetch("/api/books");
}

// Adds a book, or updates it when an id is given. The token is the anti-forgery token.
function saveBook(book, id, token) {
    return admFetch(id ? "/api/books/" + id : "/api/books", {
        method: id ? "PUT" : "POST",
        headers: { "Content-Type": "application/json", "RequestVerificationToken": token },
        body: JSON.stringify(book)
    });
}

function deleteBook(id, token) {
    return admFetch("/api/books/" + id, {
        method: "DELETE",
        headers: { "RequestVerificationToken": token }
    });
}

/* Borrowing Transactions */
function getBorrowings() {
    return admFetch("/api/borrowings");
}

function getBorrowStatus(record) {
    if (record.returnedDate) return "returned";
    if (admTime(record.dueDate) < Date.now()) return "overdue";
    return "borrowed";
}

/* Contact & Suggestions */
function getMessages() {
    return admRead(STORAGE_KEYS.messages);
}

function saveMessages(list) {
    admWrite(STORAGE_KEYS.messages, list);
}

async function addMessage(libraryId, type, message) {
    const student = await findStudent(libraryId);
    if (!student) return null;

    const entry = {
        id: admId(),
        type: type,
        message: message,
        studentName: student.name,
        studentNumber: student.studentNumber,
        createdAt: new Date().toISOString(),
        status: "New",
        reply: ""
    };

    const list = getMessages();
    list.push(entry);
    saveMessages(list);
    return entry;
}

/* Dashboard Numbers (worked out from the lists loaded from the API) */
function getDashboardStats(logs = [], borrowings = []) {
    const today = new Date();

    const borrowed = borrowings.filter(b => getBorrowStatus(b) !== "returned");
    const overdue = borrowings.filter(b => getBorrowStatus(b) === "overdue");
    const timeInsToday = logs.filter(l => admSameDay(l.timeIn, today));

    const counts = {};
    timeInsToday.forEach(l => {
        counts[l.purpose] = (counts[l.purpose] || 0) + 1;
    });
    const top = Object.keys(counts).sort((a, b) => counts[b] - counts[a])[0];

    return {
        booksBorrowed: borrowed.length,
        timeInsToday:  timeInsToday.length,
        overdueBooks:  overdue.length,
        commonPurpose: top || "-"
    };
}

/* Admin Settings - Temporary localStorage storage */

const ADMIN_SETTINGS_KEY = "iskolib_admin_settings";

function getSettings() {
    const defaults = {
        adminName: "",
        adminEmail: "",
        loanDays: 7,
        borrowLimit: 3,
        openTime: "08:00",
        closeTime: "17:00"
    };

    try {
        const saved = JSON.parse(
            localStorage.getItem(ADMIN_SETTINGS_KEY) || "{}"
        );

        return { ...defaults, ...saved };
    } catch (error) {
        return defaults;
    }
}

function saveSettings(settings) {
    const current = getSettings();

    localStorage.setItem(
        ADMIN_SETTINGS_KEY,
        JSON.stringify({ ...current, ...settings })
    );
}