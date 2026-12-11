(() => {
    const page = document.body.dataset.page || '';

    // ---- links in each navbar. key = the page's data-page value ----
    const NAVS = {
        default: [
            { key: 'home',   href: 'index.html',  label: 'Home' },
            { key: 'about',  href: 'about.html',  label: 'About' },
            { key: 'signup', href: 'signup.html', label: 'Sign up' },
            { key: 'login',  href: 'login.html',  label: 'Log in' }
        ],
        // placeholder for the admin pages: teammate edits these links
        admin: [
            { key: 'admin-dashboard', href: 'admin-dashboard.html', label: 'Dashboard' },
            { key: 'admin-menu',      href: 'admin-menu.html',      label: 'Menu' }
        ]
    };

    function build(html) {
        const t = document.createElement('template');
        t.innerHTML = html.trim();
        return t.content.firstElementChild;
    }

    // replaces <div id="..."></div> with the real element
    function mount(slotId, html) {
        const slot = document.getElementById(slotId);
        if (slot) slot.replaceWith(build(html));
    }

    // ---- animated background ----
    if (!document.querySelector('.bg')) {
        const stars = Array.from({ length: 16 }, (_, i) => `<span class="star s${i + 1}"></span>`).join('');
        document.body.prepend(build(`
            <div class="bg" aria-hidden="true">
                <span class="blob b1"></span>
                <span class="blob b2"></span>
                <span class="blob b3"></span>
                ${stars}
            </div>`));
    }

    // ---- navbar ----
    const navSlot = document.getElementById('site-navbar');
    if (navSlot) {
        const links = NAVS[navSlot.dataset.nav] || NAVS.default;
        const items = links.map((l) =>
            `<a href="${l.href}"${l.key === page ? ' class="active" aria-current="page"' : ''}>${l.label}</a>`
        ).join('');

        mount('site-navbar', `
            <nav class="navbar">
                <a href="index.html" class="brand">
                    <img src="images/iskolib-icon.svg" alt="" class="brand-icon">
                    <img src="images/iskolib-wordmark-white.svg" alt="IskoLib" class="brand-wordmark">
                </a>
                <span class="divider" aria-hidden="true"></span>
                <div class="nav-links">${items}</div>
            </nav>`);
    }

    // ---- footer ----
    mount('site-footer', `
        <footer>
            <p>IskoLib Project @ 2026</p>
            <p>PUP Manila</p>
        </footer>`);
})();
