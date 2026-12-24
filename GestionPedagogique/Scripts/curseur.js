/* Curseur personnalisé : un point exact + un anneau qui suit la souris avec un léger retard.
   La couleur suit la rubrique (variable CSS --c). Désactivé sur écran tactile.
   Les champs de saisie gardent le curseur normal. */
(function () {
    "use strict";
    if (!window.matchMedia || !window.matchMedia("(hover: hover) and (pointer: fine)").matches) { return; }

    // RALENTI : plus la valeur est petite, plus l'anneau traîne derrière la souris (0.03 = très lent, 0.2 = rapide).
    var RALENTI = 0.035;
    // TRAINEE : nombre de petites billes qui suivent la souris (0 = aucune). ONDE : cercle qui s'étend au clic (false = aucune).
    var TRAINEE = 7;
    var ONDE = true;
    var reduit = window.matchMedia("(prefers-reduced-motion: reduce)").matches;
    var racine = document.documentElement;
    var anneau = document.createElement("div");
    var point = document.createElement("div");
    anneau.className = "curseur-anneau";
    point.className = "curseur-point";
    anneau.setAttribute("aria-hidden", "true");
    point.setAttribute("aria-hidden", "true");
    document.body.appendChild(anneau);
    document.body.appendChild(point);

    var x = 0, y = 0, ax = 0, ay = 0, visible = false, image = 0;
    var traces = [], tx = [], ty = [];
    if (!reduit) {
        for (var i = 0; i < TRAINEE; i++) {
            var b = document.createElement("div");
            var taille = Math.max(2.5, 7 - i * 0.65);
            b.className = "curseur-trace";
            b.setAttribute("aria-hidden", "true");
            b.style.width = b.style.height = taille + "px";
            b.style.setProperty("--o", (0.6 - i * 0.07).toFixed(2));
            document.body.appendChild(b);
            traces.push(b); tx.push(0); ty.push(0);
        }
    }
    var CLIQUABLE = "a, button, .btn, [role='button'], summary, label[for], select";
    var SAISIE = "input:not([type='checkbox']):not([type='radio']):not([type='submit']):not([type='button']), textarea";

    function placer(el, px, py) {
        el.style.transform = "translate3d(" + px + "px," + py + "px,0) translate(-50%,-50%)";
    }

    function suivre() {
        ax += (x - ax) * RALENTI;
        ay += (y - ay) * RALENTI;
        placer(anneau, ax, ay);
        var encore = Math.abs(x - ax) > 0.2 || Math.abs(y - ay) > 0.2;
        var px = x, py = y;
        for (var i = 0; i < traces.length; i++) {
            tx[i] += (px - tx[i]) * 0.32;
            ty[i] += (py - ty[i]) * 0.32;
            placer(traces[i], tx[i], ty[i]);
            if (Math.abs(px - tx[i]) > 0.2 || Math.abs(py - ty[i]) > 0.2) { encore = true; }
            px = tx[i]; py = ty[i];
        }
        image = encore ? window.requestAnimationFrame(suivre) : 0;
    }

    function onde() {
        var o = document.createElement("div");
        o.className = "curseur-onde";
        o.setAttribute("aria-hidden", "true");
        o.style.left = x + "px";
        o.style.top = y + "px";
        o.addEventListener("animationend", function () { if (o.parentNode) { o.parentNode.removeChild(o); } });
        document.body.appendChild(o);
    }

    document.addEventListener("mousemove", function (e) {
        x = e.clientX;
        y = e.clientY;
        placer(point, x, y);
        if (!visible) {
            visible = true;
            ax = x;
            ay = y;
            for (var k = 0; k < traces.length; k++) { tx[k] = x; ty[k] = y; }
            racine.classList.add("curseur-actif");
        }
        if (reduit) {
            placer(anneau, x, y);
        } else if (!image) {
            image = window.requestAnimationFrame(suivre);
        }
    }, { passive: true });

    document.addEventListener("mouseover", function (e) {
        var cible = e.target;
        if (!cible || !cible.closest) { return; }
        var couleur = window.getComputedStyle(cible).getPropertyValue("--c");
        if (couleur && couleur.replace(/\s/g, "")) { racine.style.setProperty("--curseur", couleur.trim()); }
        anneau.classList.toggle("curseur-lien", !!cible.closest(CLIQUABLE));
        racine.classList.toggle("curseur-champ", !!cible.closest(SAISIE));
    });

    document.addEventListener("mousedown", function () {
        anneau.classList.add("curseur-appui");
        if (ONDE && !reduit && visible) { onde(); }
    });
    document.addEventListener("mouseup", function () { anneau.classList.remove("curseur-appui"); });
    document.documentElement.addEventListener("mouseleave", function () {
        visible = false;
        racine.classList.remove("curseur-actif");
    });
})();
