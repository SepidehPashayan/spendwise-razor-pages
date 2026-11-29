(function () {
    var root = document.documentElement;
    var themeButton = document.getElementById('themeBtn');

    function updateLabel() {
        if (themeButton) {
            themeButton.textContent = root.getAttribute('data-theme') === 'dark' ? '☀️ Switch to light' : '🌙 Switch to dark';
        }
    }

    if (themeButton) {
        updateLabel();

        themeButton.addEventListener('click', function () {
            var next = root.getAttribute('data-theme') === 'dark' ? 'light' : 'dark';

            root.setAttribute('data-theme', next);
            updateLabel();

            try {
                localStorage.setItem('theme', next);
            } catch (e) { }
        });
    }

    var filterForm = document.getElementById('filterForm');

    if (filterForm) {
        document.querySelectorAll('[data-autosubmit]').forEach(function (el) {
            el.addEventListener('change', function () {
                filterForm.requestSubmit();
            });
        });
    }

    document.querySelectorAll('form[data-confirm]').forEach(function (form) {
        form.addEventListener('submit', function (e) {
            if (!window.confirm(form.dataset.confirm)) {
                e.preventDefault();
            }
        });
    });

    var nav = document.getElementById('nav');

    if (nav) {
        nav.addEventListener('click', function (e) {
            var link = e.target.closest('a');

            if (!link) {
                return;
            }

            nav.querySelectorAll('a').forEach(function (a) {
                a.classList.toggle('active', a === link);
            });
        });
    }
})();
