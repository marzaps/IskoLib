/* ==========================================================================
   admin-data.js  |  IskoLib
   ==========================================================================

   NOTE FOR THE BACKEND DEVELOPER
   --------------------------------------------------------------------------
   This file is a TEMPORARY stand-in for the backend. Until the real API
   exists, it stores everything in the browser's localStorage so the frontend
   pages can be built and tested.

   Pages that load this file:
     - registration.html  -> getStudents(), saveStudents(), nextLibraryId()
     - admin-*.html       -> the get/save/add functions below
     - profile.html       -> getStudents() (looks up the Library ID)

   WHAT TO REPLACE
   - Every function below that reads or writes (getStudents, saveStudents,
     addTimeIn, addBorrowing, returnBook, addMessage, ...) should become a
     call to the real API (fetch). Keep the function names so the pages that
     call them keep working.
   - Those calls will be asynchronous (return promises), so the pages will
     need to use `await` or `.then(...)`. The frontend will adjust.
   - nextLibraryId() should be DELETED. The server must generate the Library
     ID when it saves the student, and return it in the response. localStorage
     only knows about students saved in one browser, so IDs generated here
     can clash across computers.
   - Validation (duplicate student number, valid email, etc.) must be done on
     the server too. Checks in the frontend are only for convenience.

   DATA SHAPES THE FRONTEND EXPECTS

   Student (list stored under "iskolib_students"):
     { libraryId, name, studentNumber, college, program,
       yearSection, email, registeredAt }
     - libraryId format: "LIB-0000-0000" (for now generated as
       "LIB-2026-0001": LIB-<year>-<running number>)
     - studentNumber format: "2025-00000-MN-0"

   Profile (single object under "iskolib_profile", for profile.html):
     { studentNumber, yearSection, college, program, email }
     - It has no name and no libraryId on purpose. profile.html finds the
       student by studentNumber to get the Library ID.

   Time-in log:   { id, libraryId, name, purpose, timeIn }
   Borrowing:     { id, libraryId, name, book, isbn,
                    dateBorrowed, dueDate, returnedDate }
                  status is derived: "returned" | "overdue" | "borrowed"
   Message:       { id, type, message, studentName, studentNumber,
                    createdAt, status, reply }

   All dates are ISO strings (e.g. "2026-12-08T09:30:00.000Z").
   ========================================================================== */

const STORAGE_KEYS = {
    students:   "iskolib_students",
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

/* Students */
function getStudents() {
    return admRead(STORAGE_KEYS.students);
}

// New API function
async function fetchStudentsFromApi() {
    const response = await fetch("/api/students");

    if (!response.ok) {
        throw new Error("Failed to fetch students.");
    }

    return await response.json();
}

function saveStudents(list) {
    admWrite(STORAGE_KEYS.students, list);
}

function findStudent(libraryId) {
    return getStudents().find(s => s.libraryId === libraryId) || null;
}

/* TEMPORARY: the backend should generate the Library ID (see note at top).
   Format: LIB-0000-0000, built here as LIB-<year>-<4-digit running number>,
   e.g. LIB-2026-0001, LIB-2026-0002, ... (the number restarts each year).
   If the two groups mean something else, change only this function. */
function nextLibraryId() {
    const year = new Date().getFullYear();
    const nums = getStudents()
        .map(s => /^LIB-(\d{4})-(\d{4})$/.exec(String(s.libraryId)))
        .filter(m => m && Number(m[1]) === year)
        .map(m => parseInt(m[2], 10));
    const next = (nums.length ? Math.max.apply(null, nums) : 0) + 1;
    return "LIB-" + year + "-" + String(next).padStart(4, "0");
}

/* Time-in Logs*/
function getTimeInLogs() {
    return admRead(STORAGE_KEYS.logs);
}

function saveTimeInLogs(list) {
    admWrite(STORAGE_KEYS.logs, list);
}

function addTimeIn(libraryId, purpose) {
    const student = findStudent(libraryId);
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
async function getBorrowings() {
    const response = await fetch("/api/borrowings");

    if (!response.ok) {
        throw new Error("Failed to fetch borrowing records.");
    }

    return await response.json();
}

function saveBorrowings(list) {
    admWrite(STORAGE_KEYS.borrowings, list);
}

function addBorrowing(libraryId, book, isbn, days) {
    const student = findStudent(libraryId);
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

function addMessage(libraryId, type, message) {
    const student = findStudent(libraryId);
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
        totalUsers:    getStudents().length,
        booksBorrowed: borrowed.length,
        timeInsToday:  timeInsToday.length,
        overdueBooks:  overdue.length,
        commonPurpose: top || "-"
    };
}