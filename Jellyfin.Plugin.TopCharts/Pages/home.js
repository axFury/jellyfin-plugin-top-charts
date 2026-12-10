(function () {
    'use strict';

    const SCRIPT_ID = 'a2b1d5e8-6f43-4c79-9e2a-1b7c8d4f6035-homepage';
    const ROOT_ID = 'topChartsHomeSections';
    const STYLE_ID = 'topChartsHomeStyles';
    let cachedData = null;
    let loading = false;
    let lastLoadedAt = 0;

    function apiClient() {
        return window.ApiClient || window.apiClient || null;
    }

    function getJson(path) {
        const api = apiClient();
        if (!api || typeof api.getJSON !== 'function') {
            return Promise.reject(new Error('Jellyfin ApiClient is not ready.'));
        }
        return api.getJSON(api.getUrl(path));
    }

    function postJson(path, data) {
        const api = apiClient();
        if (!api || typeof api.ajax !== 'function') {
            return Promise.reject(new Error('Jellyfin ApiClient is not ready.'));
        }
        return api.ajax({
            url: api.getUrl(path),
            type: 'POST',
            data: JSON.stringify(data),
            contentType: 'application/json; charset=utf-8',
            dataType: 'json'
        });
    }

    function addStyles() {
        if (document.getElementById(STYLE_ID)) return;
        const style = document.createElement('style');
        style.id = STYLE_ID;
        style.textContent = [
            '#' + ROOT_ID + '{margin:1.5em 0 2em;order:4;min-width:0}',
            '#' + ROOT_ID + ' .tc-heading{display:flex;align-items:center;justify-content:space-between;gap:1em;padding:0 1.5%;margin-bottom:.65em}',
            '#' + ROOT_ID + ' .tc-title{font-size:1.55em;font-weight:700;margin:0}',
            '#' + ROOT_ID + ' .tc-subtitle{opacity:.68;font-size:.88em;margin:.25em 0 0}',
            '#' + ROOT_ID + ' .tc-refresh{border:0;border-radius:999px;padding:.55em 1em;background:var(--theme-secondary-background);color:var(--theme-text);cursor:pointer}',
            '#' + ROOT_ID + ' .tc-row{margin:1.2em 0 1.7em}',
            '#' + ROOT_ID + ' .tc-row-title{font-size:1.25em;font-weight:700;margin:0 0 .65em;padding:0 1.5%}',
            '#' + ROOT_ID + ' .tc-scroller{display:flex;gap:1em;overflow-x:auto;overflow-y:hidden;padding:.5em 1.5% 1.2em;scrollbar-width:thin;scroll-snap-type:x proximity}',
            '#' + ROOT_ID + ' .tc-card{position:relative;flex:0 0 164px;min-width:0;scroll-snap-align:start;border-radius:8px;overflow:hidden;background:var(--theme-card-background,#222);box-shadow:0 2px 8px #0003}',
            '#' + ROOT_ID + ' .tc-poster{position:relative;aspect-ratio:2/3;background:linear-gradient(145deg,#252525,#111);overflow:hidden}',
            '#' + ROOT_ID + ' .tc-poster img{display:block;width:100%;height:100%;object-fit:cover}',
            '#' + ROOT_ID + ' .tc-placeholder{display:flex;align-items:center;justify-content:center;text-align:center;padding:1em;color:#eee;font-weight:700;font-size:1.05em;height:100%;box-sizing:border-box}',
            '#' + ROOT_ID + ' .tc-rank{position:absolute;left:.12em;bottom:-.2em;font-size:4.3em;line-height:1;font-weight:900;color:#fff;text-shadow:0 2px 7px #000,0 0 2px #000;pointer-events:none}',
            '#' + ROOT_ID + ' .tc-body{padding:.65em .7em .75em}',
            '#' + ROOT_ID + ' .tc-name{font-weight:700;line-height:1.25;min-height:2.5em;display:-webkit-box;-webkit-line-clamp:2;-webkit-box-orient:vertical;overflow:hidden}',
            '#' + ROOT_ID + ' .tc-meta{font-size:.78em;opacity:.7;margin:.35em 0 .55em;min-height:1.2em}',
            '#' + ROOT_ID + ' .tc-status{font-size:.78em;margin:.25em 0 .55em;min-height:1.2em}',
            '#' + ROOT_ID + ' .tc-status.available{color:var(--theme-success-color,#46a758)}',
            '#' + ROOT_ID + ' .tc-action{width:100%;border:0;border-radius:5px;padding:.58em .4em;font-weight:700;cursor:pointer;background:var(--theme-primary-color);color:var(--theme-primary-text)}',
            '#' + ROOT_ID + ' .tc-action:disabled{opacity:.55;cursor:wait}',
            '#' + ROOT_ID + ' .tc-message{padding:1em 1.5%;opacity:.8}',
            '@media(max-width:600px){#' + ROOT_ID + ' .tc-card{flex-basis:138px}#' + ROOT_ID + ' .tc-title{font-size:1.3em}}'
        ].join('\n');
        document.head.appendChild(style);
    }

    function make(tag, className, text) {
        const element = document.createElement(tag);
        if (className) element.className = className;
        if (text !== undefined && text !== null) element.textContent = text;
        return element;
    }

    function makeCard(entry, mediaType) {
        const card = make('article', 'tc-card');
        const poster = make('div', 'tc-poster');
        if (entry.posterUrl) {
            const image = document.createElement('img');
            image.loading = 'lazy';
            image.alt = entry.chart.title || '';
            image.src = /^https?:\\/\\//i.test(entry.posterUrl) ? entry.posterUrl : apiClient().getUrl(entry.posterUrl);
            image.onerror = function () {
                image.remove();
                poster.appendChild(make('div', 'tc-placeholder', entry.chart.title));
            };
            poster.appendChild(image);
        } else {
            poster.appendChild(make('div', 'tc-placeholder', entry.chart.title));
        }

        poster.appendChild(make('span', 'tc-rank', String(entry.chart.rank)));
        card.appendChild(poster);

        const body = make('div', 'tc-body');
        body.appendChild(make('div', 'tc-name', entry.chart.title));
        const meta = [entry.chart.season, entry.chart.weeksInTop10 + ' semaine(s) dans le Top 10']
            .filter(Boolean).join(' · ');
        body.appendChild(make('div', 'tc-meta', meta));

        const status = make('div', 'tc-status' + (entry.available ? ' available' : ''),
            entry.available ? 'Disponible sur AxFlix' : 'Absent de la bibliothèque');
        body.appendChild(status);

        const action = make('button', 'tc-action',
            entry.available ? '▶ Regarder' : '＋ Demander');
        action.type = 'button';

        if (entry.available && entry.itemId) {
            action.addEventListener('click', function () {
                if (window.Dashboard && typeof window.Dashboard.navigate === 'function') {
                    window.Dashboard.navigate('details?id=' + encodeURIComponent(entry.itemId));
                } else {
                    window.location.hash = '#!/details?id=' + encodeURIComponent(entry.itemId);
                }
            });
        } else {
            action.addEventListener('click', function () {
                requestTitle(entry, mediaType, action, status);
            });
        }

        body.appendChild(action);
        card.appendChild(body);
        return card;
    }

    function requestTitle(entry, mediaType, button, status) {
        const send = function (year) {
            button.disabled = true;
            button.textContent = 'Envoi…';
            postJson('TopCharts/Seerr/Request', {
                title: entry.chart.title,
                mediaType: mediaType,
                year: year || null
            }).then(function (result) {
                status.textContent = result.message || 'Demande traitée.';
                button.textContent = result.status === 'requested' ? '✓ Demandé' : 'Demande traitée';
                if (result.status !== 'requested' && result.status !== 'already_requested' && result.status !== 'already_available') {
                    button.disabled = false;
                    button.textContent = 'Réessayer';
                }
            }).catch(function (error) {
                if (error && error.status === 409) {
                    const yearInput = window.prompt('Plusieurs résultats correspondent. Indique l’année de sortie :');
                    if (yearInput && /^\d{4}$/.test(yearInput)) {
                        send(Number(yearInput));
                        return;
                    }
                    status.textContent = 'Ajoute une année pour identifier précisément ce titre.';
                } else if (error && error.status === 400) {
                    status.textContent = 'Seerr n’est pas configuré ou la demande est invalide.';
                } else {
                    status.textContent = 'Impossible de contacter Seerr. Réessaie plus tard.';
                }
                button.disabled = false;
                button.textContent = 'Réessayer';
            });
        };

        send(null);
    }

    function makeRow(title, entries, mediaType) {
        const row = make('section', 'tc-row');
        row.appendChild(make('h2', 'tc-row-title', title));
        if (!entries || entries.length === 0) {
            row.appendChild(make('div', 'tc-message', 'Aucun classement disponible pour cette catégorie.'));
            return row;
        }
        const scroller = make('div', 'tc-scroller');
        entries.forEach(function (entry) {
            scroller.appendChild(makeCard(entry, mediaType));
        });
        row.appendChild(scroller);
        return row;
    }

    function render(data) {
        const root = document.getElementById(ROOT_ID);
        if (!root) return;
        root.replaceChildren();

        const heading = make('div', 'tc-heading');
        const titleGroup = document.createElement('div');
        titleGroup.appendChild(make('h2', 'tc-title', 'Netflix Top 10'));
        titleGroup.appendChild(make('div', 'tc-subtitle',
            'Classement France · Semaine du ' + data.week));
        heading.appendChild(titleGroup);

        const refresh = make('button', 'tc-refresh', '↻ Actualiser');
        refresh.type = 'button';
        refresh.addEventListener('click', function () {
            load(true);
        });
        heading.appendChild(refresh);
        root.appendChild(heading);
        root.appendChild(makeRow('Films', data.movies, 'movie'));
        root.appendChild(makeRow('Séries', data.series, 'tv'));
    }

    function load(force) {
        if (loading) return;
        if (!force && cachedData && Date.now() - lastLoadedAt < 15 * 60 * 1000) {
            render(cachedData);
            return;
        }

        const root = document.getElementById(ROOT_ID);
        if (!root) return;
        loading = true;
        root.replaceChildren(make('div', 'tc-message', 'Chargement du Netflix Top 10…'));

        const task = force
            ? postJson('TopCharts/Netflix/Refresh', {})
            : Promise.resolve();

        task.then(function () {
            return getJson('TopCharts/Netflix/Library');
        }).then(function (data) {
            cachedData = data;
            lastLoadedAt = Date.now();
            render(data);
        }).catch(function (error) {
            console.error('[Jellyfin Top Charts] Unable to load charts.', error);
            const currentRoot = document.getElementById(ROOT_ID);
            if (currentRoot) {
                currentRoot.replaceChildren(make('div', 'tc-message',
                    'Impossible de charger le Top 10. Vérifie la configuration du plugin et réessaie.'));
                const retry = make('button', 'tc-refresh', 'Réessayer');
                retry.type = 'button';
                retry.addEventListener('click', function () { load(true); });
                currentRoot.appendChild(retry);
            }
        }).finally(function () {
            loading = false;
        });
    }

    function findHomeContainer() {
        return document.querySelector('.homeSectionsContainer')
            || document.querySelector('.homePage .sections')
            || document.querySelector('#homeTab .sections')
            || document.querySelector('.homePage');
    }

    function mount() {
        const container = findHomeContainer();
        if (!container) return;

        let root = document.getElementById(ROOT_ID);
        if (root && root.parentElement === container) return;
        if (root) root.remove();

        addStyles();
        root = make('div', 'verticalSection');
        root.id = ROOT_ID;
        root.setAttribute('data-topcharts-home', 'true');

        if (container.classList.contains('homeSectionsContainer')) {
            container.appendChild(root);
        } else {
            const firstSection = container.querySelector('.verticalSection');
            if (firstSection) container.insertBefore(root, firstSection);
            else container.appendChild(root);
        }

        load(false);
    }

    function start() {
        if (window.__jellyfinTopChartsHomeStarted === SCRIPT_ID) return;
        window.__jellyfinTopChartsHomeStarted = SCRIPT_ID;

        const observer = new MutationObserver(function () {
            if (!document.getElementById(ROOT_ID)) mount();
        });
        observer.observe(document.body, { childList: true, subtree: true });

        window.addEventListener('hashchange', function () {
            window.setTimeout(mount, 300);
        });
        window.setTimeout(mount, 400);
        window.setTimeout(mount, 1400);
    }

    if (document.readyState === 'loading') {
        document.addEventListener('DOMContentLoaded', start, { once: true });
    } else {
        start();
    }
})();