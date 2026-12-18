document.addEventListener("DOMContentLoaded", () => {
    const sidebarToggle = document.getElementById("sidebarToggle");
    const layout = document.querySelector(".layout");

    if (!sidebarToggle || !layout) return;

    sidebarToggle.addEventListener("click", () => {
        layout.classList.toggle("sidebar-collapsed");
    });
});

/* ---------- Page arrows for long lists ----------
   const pager = admPager(elementToPlaceItAfter, 10, render);
   In render(): const pageItems = pager.slice(list, key);  then draw pageItems.
   key is any text that changes when the search/filter/sort changes; the pager
   goes back to page 1 whenever it changes. */
function admPager(afterEl, pageSize, onChange) {
    let page = 0;
    let lastKey = null;

    const bar = document.createElement("div");
    bar.className = "pager";
    bar.hidden = true;
    bar.innerHTML =
        '<button type="button" class="pager-btn" data-dir="-1" aria-label="Previous page"><i class="ti ti-chevron-left" aria-hidden="true"></i></button>' +
        '<span class="pager-info"></span>' +
        '<button type="button" class="pager-btn" data-dir="1" aria-label="Next page"><i class="ti ti-chevron-right" aria-hidden="true"></i></button>';
    afterEl.insertAdjacentElement("afterend", bar);

    const info = bar.querySelector(".pager-info");
    const prev = bar.querySelector('[data-dir="-1"]');
    const next = bar.querySelector('[data-dir="1"]');

    prev.addEventListener("click", () => { page--; onChange(); });
    next.addEventListener("click", () => { page++; onChange(); });

    return {
        slice(list, key) {
            if (key !== lastKey) { page = 0; lastKey = key; }
            const pages = Math.max(1, Math.ceil(list.length / pageSize));
            if (page > pages - 1) page = pages - 1;
            if (page < 0) page = 0;

            bar.hidden = list.length <= pageSize;
            info.textContent = "Page " + (page + 1) + " of " + pages + " (" + list.length + " total)";
            prev.disabled = page === 0;
            next.disabled = page >= pages - 1;

            return list.slice(page * pageSize, (page + 1) * pageSize);
        }
    };
}

/* ---------- Ask before logging out ---------- */
function admConfirmLogout() {
    let dlg = document.getElementById("logoutDialog");

    if (!dlg) {
        dlg = document.createElement("dialog");
        dlg.id = "logoutDialog";
        dlg.className = "logout-dialog";
        dlg.innerHTML =
            '<h3>Log out?</h3>' +
            '<p>Are you sure you want to log out of the admin panel?</p>' +
            '<div class="logout-actions">' +
            '<button type="button" class="logout-cancel">Stay</button>' +
            '<button type="button" class="logout-yes">Yes, log out</button>' +
            '</div>';
        document.body.appendChild(dlg);

        dlg.querySelector(".logout-cancel").addEventListener("click", () => dlg.close());
        dlg.querySelector(".logout-yes").addEventListener("click", () => {
            document.getElementById("logoutForm").submit();
        });
        dlg.addEventListener("click", (e) => { if (e.target === dlg) dlg.close(); });
    }

    dlg.showModal();
}