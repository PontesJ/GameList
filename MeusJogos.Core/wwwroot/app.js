// Lembra a posição da rolagem da tela inicial ao abrir um jogo e voltar.
window.meusJogos = window.meusJogos || (function () {
    let homeY = 0;
    let installed = false;

    return {
        trackHomeScroll: function () {
            if (installed) return;
            installed = true;
            // Fase de captura: roda antes do Blazor trocar de página, enquanto a lista ainda está na tela.
            document.addEventListener('click', function (e) {
                if (document.querySelector('[data-home-list]') && e.target.closest('a')) {
                    homeY = window.scrollY;
                }
            }, true);
        },
        restoreHomeScroll: function () {
            window.scrollTo(0, homeY);
        },
        resetHomeScroll: function () {
            homeY = 0;
            window.scrollTo(0, 0);
        }
    };
})();
