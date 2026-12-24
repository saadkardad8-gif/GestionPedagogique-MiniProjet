/* Composants d'interface : notifications (toasts), fenêtre de confirmation (modal) et palette de commandes (Ctrl + K).
   JavaScript simple, sans bibliothèque : tout est construit avec le DOM. */
(function () {
    "use strict";

    function el(tag, classe, texte) {
        var e = document.createElement(tag);
        if (classe) e.className = classe;
        if (texte !== undefined) e.textContent = texte;
        return e;
    }

    /* ---------- Notifications : les succès disparaissent seuls, les erreurs restent jusqu'à fermeture ---------- */
    function fermerToast(t) {
        if (!t || !t.parentNode) return;
        t.classList.add("sortie");
        setTimeout(function () { if (t.parentNode) t.parentNode.removeChild(t); }, 220);
    }
    document.addEventListener("click", function (e) {
        var b = e.target.closest ? e.target.closest("[data-fermer-toast]") : null;
        if (b) fermerToast(b.closest(".toast-app"));
    });
    var succes = document.querySelectorAll(".toast-succes");
    for (var i = 0; i < succes.length; i++) {
        (function (t) { setTimeout(function () { fermerToast(t); }, 6000); })(succes[i]);
    }
    // Pour les autres scripts : GP.notifier("Texte", "succes" | "erreur")
    function notifier(texte, type) {
        var zone = document.getElementById("toasts");
        if (!zone) return;
        var t = el("div", "toast-app toast-" + (type === "erreur" ? "erreur" : "succes"));
        t.setAttribute("role", type === "erreur" ? "alert" : "status");
        t.appendChild(el("span", "toast-icone", type === "erreur" ? "!" : "\u2713"));
        t.appendChild(el("span", "toast-texte", texte));
        var b = el("button", "btn-close");
        b.type = "button"; b.setAttribute("aria-label", "Fermer la notification");
        b.addEventListener("click", function () { fermerToast(t); });
        t.appendChild(b);
        zone.appendChild(t);
        if (type !== "erreur") setTimeout(function () { fermerToast(t); }, 6000);
    }

    /* ---------- Fenêtre modale ---------- */
    var dernierFocus = null;
    function ouvrirModal(options) {
        // options : titre, corps (texte ou noeud), boutons [{ libelle, classe, action }]
        fermerModal();
        dernierFocus = document.activeElement;
        var fond = el("div", "modal-fond");
        fond.id = "modal-app";
        var boite = el("div", "modal-boite");
        boite.setAttribute("role", "dialog");
        boite.setAttribute("aria-modal", "true");
        boite.setAttribute("aria-labelledby", "modal-titre");
        var titre = el("h2", "modal-titre", options.titre || "");
        titre.id = "modal-titre";
        boite.appendChild(titre);
        var corps = el("div", "modal-corps");
        if (typeof options.corps === "string") corps.textContent = options.corps; else if (options.corps) corps.appendChild(options.corps);
        boite.appendChild(corps);
        var pied = el("div", "modal-pied");
        var premier = null;
        (options.boutons || [{ libelle: "Fermer", classe: "btn btn-contour" }]).forEach(function (def) {
            var b = el("button", def.classe || "btn btn-contour", def.libelle);
            b.type = "button";
            b.addEventListener("click", function () { fermerModal(); if (def.action) def.action(); });
            pied.appendChild(b);
            if (!premier) premier = b;
        });
        boite.appendChild(pied);
        fond.appendChild(boite);
        fond.addEventListener("mousedown", function (e) { if (e.target === fond) fermerModal(); });
        document.body.appendChild(fond);
        document.body.classList.add("modal-ouvert");
        (pied.lastChild || premier).focus();
    }
    function fermerModal() {
        var m = document.getElementById("modal-app");
        if (m) m.parentNode.removeChild(m);
        document.body.classList.remove("modal-ouvert");
        if (dernierFocus && dernierFocus.focus) { try { dernierFocus.focus(); } catch (e) { } dernierFocus = null; }
    }
    // Échap ferme la modale ; Tab reste dans la modale.
    document.addEventListener("keydown", function (e) {
        var m = document.getElementById("modal-app");
        if (!m) return;
        if (e.key === "Escape") { e.preventDefault(); fermerModal(); }
        if (e.key === "Tab") {
            var f = m.querySelectorAll("button, [href], input");
            if (!f.length) return;
            var a = f[0], z = f[f.length - 1];
            if (e.shiftKey && document.activeElement === a) { e.preventDefault(); z.focus(); }
            else if (!e.shiftKey && document.activeElement === z) { e.preventDefault(); a.focus(); }
        }
    });
    // Utilisation dans une page : <a|button data-confirmer="Message" data-titre="Titre" data-bouton="Libellé">.
    // Pour un lien, la navigation continue après « confirmer » ; pour un bouton de formulaire, le formulaire est envoyé.
    document.addEventListener("click", function (e) {
        var c = e.target.closest ? e.target.closest("[data-confirmer]") : null;
        if (!c || c.getAttribute("data-confirme") === "1") return;
        e.preventDefault();
        ouvrirModal({
            titre: c.getAttribute("data-titre") || "Confirmer l'action",
            corps: c.getAttribute("data-confirmer"),
            boutons: [
                { libelle: "Annuler", classe: "btn btn-contour" },
                { libelle: c.getAttribute("data-bouton") || "Confirmer", classe: "btn btn-section", action: function () {
                    c.setAttribute("data-confirme", "1");
                    if (c.tagName === "A") { window.location.href = c.href; } else { c.click(); }
                } }
            ]
        });
    });

    /* ---------- Palette de commandes (Ctrl + K) ---------- */
    var racine = (window.GP && window.GP.racine) || "/";
    var pages = [
        { type: "Page", libelle: "Accueil", url: racine },
        { type: "Page", libelle: "Filières", url: racine + "Filieres" },
        { type: "Page", libelle: "Étudiants", url: racine + "Etudiants" },
        { type: "Page", libelle: "Enseignants", url: racine + "Enseignants" },
        { type: "Page", libelle: "Modules", url: racine + "Modules" },
        { type: "Page", libelle: "Inscriptions", url: racine + "Inscriptions" },
        { type: "Page", libelle: "Statistiques par filière", url: racine + "Filieres/Statistiques" },
        { type: "Action", libelle: "Ajouter un étudiant", url: racine + "Etudiants/Create" },
        { type: "Action", libelle: "Ajouter un enseignant", url: racine + "Enseignants/Create" },
        { type: "Action", libelle: "Ajouter un module", url: racine + "Modules/Create" },
        { type: "Action", libelle: "Ajouter une filière", url: racine + "Filieres/Create" },
        { type: "Action", libelle: "Inscrire un étudiant à un module", url: racine + "Inscriptions/Create" }
    ].concat(window.GP && window.GP.pagesSupplementaires ? window.GP.pagesSupplementaires : []);

    var palette = null, champ = null, liste = null, elements = [], actif = 0, minuterie = null, requete = 0;

    function normaliser(s) { return (s || "").toLowerCase().normalize("NFD").replace(/[\u0300-\u036f]/g, ""); }

    function dessiner() {
        liste.innerHTML = "";
        if (!elements.length) {
            liste.appendChild(el("li", "palette-vide", "Aucun résultat. Essayez un nom, un module ou une page."));
            return;
        }
        elements.forEach(function (it, i) {
            var li = el("li", "palette-item" + (i === actif ? " actif" : ""));
            li.setAttribute("role", "option");
            li.appendChild(el("span", "palette-type", it.type));
            var txt = el("span", "palette-texte");
            txt.appendChild(el("span", "palette-libelle", it.libelle));
            if (it.detail) txt.appendChild(el("span", "palette-detail", it.detail));
            li.appendChild(txt);
            li.addEventListener("mousemove", function () { actif = i; marquer(); });
            li.addEventListener("click", function () { aller(it); });
            liste.appendChild(li);
        });
    }
    function marquer() {
        var l = liste.children;
        for (var i = 0; i < l.length; i++) l[i].classList.toggle("actif", i === actif);
        if (l[actif] && l[actif].scrollIntoView) l[actif].scrollIntoView({ block: "nearest" });
    }
    function aller(it) { window.location.href = it.url; }

    function filtrerPages(texte) {
        var n = normaliser(texte);
        if (!n) return pages.slice(0, 8);
        return pages.filter(function (p) { return normaliser(p.libelle).indexOf(n) !== -1; });
    }
    function chercher() {
        var texte = champ.value.replace(/[<>]/g, "").trim();
        var locaux = filtrerPages(texte);
        elements = locaux; actif = 0; dessiner();
        if (texte.length < 2 || !window.GP || !window.GP.suggestions) return;
        clearTimeout(minuterie);
        var mon = ++requete;
        minuterie = setTimeout(function () {
            var xhr = new XMLHttpRequest();
            xhr.open("GET", window.GP.suggestions + "?q=" + encodeURIComponent(texte));
            xhr.onload = function () {
                if (mon !== requete || xhr.status !== 200) return;
                try {
                    var donnees = JSON.parse(xhr.responseText).map(function (d) { return { type: d.type, libelle: d.libelle, detail: d.detail, url: d.url }; });
                    donnees.push({ type: "Recherche", libelle: "Voir tous les résultats pour « " + texte + " »", url: racine + "Home/Recherche?q=" + encodeURIComponent(texte) });
                    elements = locaux.concat(donnees); actif = 0; dessiner();
                } catch (err) { }
            };
            xhr.send();
        }, 180);
    }
    function ouvrirPalette() {
        if (palette) { champ.focus(); return; }
        dernierFocus = document.activeElement;
        palette = el("div", "palette-fond");
        var boite = el("div", "palette-boite");
        boite.setAttribute("role", "dialog");
        boite.setAttribute("aria-modal", "true");
        boite.setAttribute("aria-label", "Palette de commandes");
        champ = el("input", "palette-champ");
        champ.type = "text"; champ.placeholder = "Aller à une page, une fiche, un étudiant…";
        champ.setAttribute("autocomplete", "off"); champ.setAttribute("aria-label", "Rechercher une commande ou une fiche");
        liste = el("ul", "palette-liste");
        liste.setAttribute("role", "listbox");
        var aide = el("div", "palette-aide");
        aide.appendChild(el("span", "", "↑ ↓ pour choisir · Entrée pour ouvrir · Échap pour fermer"));
        var raccourcis = el("button", "palette-lien", "Raccourcis");
        raccourcis.type = "button";
        raccourcis.addEventListener("click", function () { fermerPalette(); afficherRaccourcis(); });
        aide.appendChild(raccourcis);
        boite.appendChild(champ); boite.appendChild(liste); boite.appendChild(aide);
        palette.appendChild(boite);
        palette.addEventListener("mousedown", function (e) { if (e.target === palette) fermerPalette(); });
        document.body.appendChild(palette);
        document.body.classList.add("modal-ouvert");
        champ.addEventListener("input", chercher);
        champ.addEventListener("keydown", function (e) {
            if (e.key === "ArrowDown") { e.preventDefault(); if (elements.length) { actif = (actif + 1) % elements.length; marquer(); } }
            else if (e.key === "ArrowUp") { e.preventDefault(); if (elements.length) { actif = (actif - 1 + elements.length) % elements.length; marquer(); } }
            else if (e.key === "Enter") { e.preventDefault(); if (elements[actif]) aller(elements[actif]); }
            else if (e.key === "Escape") { e.preventDefault(); fermerPalette(); }
        });
        chercher();
        champ.focus();
    }
    function fermerPalette() {
        if (!palette) return;
        palette.parentNode.removeChild(palette);
        palette = null;
        document.body.classList.remove("modal-ouvert");
        if (dernierFocus && dernierFocus.focus) { try { dernierFocus.focus(); } catch (e) { } dernierFocus = null; }
    }

    function afficherRaccourcis() {
        var liste = el("dl", "raccourcis");
        [["Ctrl + K", "Ouvrir la palette de commandes"], ["/", "Placer le curseur dans la recherche globale"], ["?", "Afficher cette aide"], ["Échap", "Fermer une fenêtre"]].forEach(function (r) {
            var dt = el("dt"); dt.appendChild(el("kbd", "", r[0]));
            liste.appendChild(dt); liste.appendChild(el("dd", "", r[1]));
        });
        ouvrirModal({ titre: "Raccourcis clavier", corps: liste, boutons: [{ libelle: "Fermer", classe: "btn btn-section" }] });
    }

    document.addEventListener("keydown", function (e) {
        if ((e.ctrlKey || e.metaKey) && (e.key === "k" || e.key === "K")) { e.preventDefault(); ouvrirPalette(); return; }
        var cible = e.target.tagName;
        if (e.key === "?" && cible !== "INPUT" && cible !== "TEXTAREA" && cible !== "SELECT" && !document.getElementById("modal-app") && !palette) {
            e.preventDefault(); afficherRaccourcis();
        }
    });
    var bouton = document.getElementById("ouvrir-palette");
    if (bouton) bouton.addEventListener("click", ouvrirPalette);

    window.GP = window.GP || {};
    window.GP.notifier = notifier;
    window.GP.ouvrirModal = ouvrirModal;
})();
