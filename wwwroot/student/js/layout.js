
(() => {
    const page = document.body.dataset.page || '';

    // Navigation links for ASP.NET MVC
    const NAVS = {
        default: [
            { key: 'home', href: '/', label: 'Home' },
            { key: 'about', href: '/Home/About', label: 'About' },
            { key: 'signup', href: '/Account/Signup', label: 'Sign up' },
            { key: 'login', href: '/Account/Login', label: 'Log in' }
        ],

        admin: [
            { key: 'admin-dashboard', href: '/Admin/Index', label: 'Dashboard' },
            { key: 'admin-menu', href: '/Admin/Index', label: 'Menu' }
        ]
    };

    // Base paths for student assets
    const IMAGE_PATH = '/student/images/';

    function build(html) {
        const t = document.createElement('template');
        t.innerHTML = html.trim();
        return t.content.firstElementChild;
    }

    function mount(slotId, html) {
        const slot = document.getElementById(slotId);
        if (slot) slot.replaceWith(build(html));
    }

    // Animated background
    if (!document.querySelector('.bg')) {
        const stars = Array.from(
            { length: 16 },
            (_, i) => `<span class="star s${i + 1}"></span>`
        ).join('');

        document.body.prepend(build(`
            <div class="bg" aria-hidden="true">
                <span class="blob b1"></span>
                <span class="blob b2"></span>
                <span class="blob b3"></span>
                ${stars}
            </div>
        `));
    }

    // Navbar
    const navSlot = document.getElementById('site-navbar');

    if (navSlot) {
        const links = NAVS[navSlot.dataset.nav] || NAVS.default;

        const items = links.map((link) => {
            const active = link.key === page;

            return `
                <a href="${link.href}"
                   ${active ? 'class="active" aria-current="page"' : ''}>
                    ${link.label}
                </a>
            `;
        }).join('');

        mount('site-navbar', `
            <nav class="navbar">
                <a href="/" class="brand">
                    <img
                        src="${IMAGE_PATH}iskolib-icon.svg"
                        alt=""
                        class="brand-icon">

                    <img
                        src="${IMAGE_PATH}iskolib-wordmark-white.svg"
                        alt="IskoLib"
                        class="brand-wordmark">
                </a>

                <span class="divider" aria-hidden="true"></span>

                <div class="nav-links">
                    ${items}
                </div>
            </nav>
        `);
    }

    // Footer
    mount('site-footer', `
        <footer>
            <p>IskoLib Project @ 2026</p>
            <p>PUP Manila</p>
        </footer>
    `);
})();
