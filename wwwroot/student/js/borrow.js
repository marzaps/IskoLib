async function borrowBook(book, token) {
    const response = await fetch("/api/my-borrowings", {
        method: "POST",
        credentials: "same-origin",
        headers: { "Content-Type": "application/json", "RequestVerificationToken": token },
        body: JSON.stringify(book)
    });

    if (response.status === 401) window.location.href = "/Account/Login";

    if (!response.ok) {
        const body = await response.json().catch(() => null);
        throw new Error((body && body.message) || "Could not borrow the book (HTTP " + response.status + ")");
    }
}
