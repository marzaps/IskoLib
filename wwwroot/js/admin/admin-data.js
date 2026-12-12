/* ==========================================================================
   admin-data.js  |  IskoLib
   ==========================================================================

   Students come from the database through GET /api/students
   (StudentsApiController, Admin only). getStudents() and findStudent() are
   asynchronous, so call them with `await`.

   Everything else below (time-in logs, purposes, books, borrowings, messages)
   is still a TEMPORARY stand-in that uses the browser's localStorage.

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
    logs:       "iskolib_timein_logs",
    borrowings: "iskolib_borrowings",
    purposes:   "iskolib_purposes",
    books:      "iskolib_books",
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

/* Students (from the database, Admin only) */
async function getStudents() {
    const response = await fetch("/api/students", {
        headers: { "Accept": "application/json" },
        credentials: "same-origin"
    });

    // Not logged in (or the login expired)
    if (response.status === 401) {
        window.location.href = "/Account/Login";
    }

    if (!response.ok) {
        throw new Error("Could not load students (HTTP " + response.status + ")");
    }

    return response.json();
}

async function findStudent(libraryId) {
    const students = await getStudents();
    return students.find(s => s.libraryId === libraryId) || null;
}

/* Time-in Logs*/
function getTimeInLogs() {
    return admRead(STORAGE_KEYS.logs);
}

function saveTimeInLogs(list) {
    admWrite(STORAGE_KEYS.logs, list);
}

async function addTimeIn(libraryId, purpose) {
    const student = await findStudent(libraryId);
    if (!student) return null;

    const entry = {
        id: admId(),
        libraryId: student.libraryId,
        name: student.name,
        purpose: purpose,
        timeIn: new Date().toISOString()
    };

    const list = getTimeInLogs();
    list.push(entry);
    saveTimeInLogs(list);
    return entry;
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
    return admRead(STORAGE_KEYS.books);
}

function saveBooks(list) {
    admWrite(STORAGE_KEYS.books, list);
}

/* Borrowing Transactions */
function getBorrowings() {
    return admRead(STORAGE_KEYS.borrowings);
}

function saveBorrowings(list) {
    admWrite(STORAGE_KEYS.borrowings, list);
}

async function addBorrowing(libraryId, book, isbn, days) {
    const student = await findStudent(libraryId);
    if (!student) return null;

    const due = new Date();
    due.setDate(due.getDate() + (days || 7));

    const entry = {
        id: admId(),
        libraryId: student.libraryId,
        name: student.name,
        book: book,
        isbn: isbn || "",
        dateBorrowed: new Date().toISOString(),
        dueDate: due.toISOString(),
        returnedDate: ""
    };

    const list = getBorrowings();
    list.push(entry);
    saveBorrowings(list);
    return entry;
}

function returnBook(borrowId) {
    const list = getBorrowings();
    const entry = list.find(b => b.id === borrowId);
    if (entry && !entry.returnedDate) {
        entry.returnedDate = new Date().toISOString();
        saveBorrowings(list);
    }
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

/* Dashboard Numbers
   (the backend can compute these server-side and return them in one call) */
function getDashboardStats() {
    const today = new Date();
    const borrowings = getBorrowings();
    const logs = getTimeInLogs();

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