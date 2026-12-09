document.addEventListener("DOMContentLoaded", () => {
    const sidebarToggle = document.getElementById("sidebarToggle");
    const layout = document.querySelector(".layout");

    if (!sidebarToggle || !layout) return;

    sidebarToggle.addEventListener("click", () => {
        layout.classList.toggle("sidebar-collapsed");
    });
});