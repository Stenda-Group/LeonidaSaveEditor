// Leonida Save Editor — interface. Toute la logique de fichier est côté C# (Pont.cs) :
// la page envoie des demandes { id, action, … } et reçoit { id, ok, donnees | code, detail }.
import { LANGUES, choisirLangue, langueActuelle, t, traduirePage, chargerStats, nomStat, nomSujet, cleStat, nomObjet } from './i18n.js';

const $ = s => document.querySelector(s);
const $$ = s => [...document.querySelectorAll(s)];
const esc = s => String(s ?? '').replace(/[&<>"']/g, c => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' })[c]);

// ---------------------------------------------------------------- 1. Pont vers C#
const vue = window.chrome?.webview;
const attentes = new Map();
let prochainId = 1;

if (vue) vue.addEventListener('message', e => {
  const m = e.data;
  const a = attentes.get(m?.rid);
  if (!a) return;
  attentes.delete(m.rid);
  m.ok ? a.ok(m.donnees) : a.ko({ code: m.code, detail: m.detail });
});

function appel(action, params = {}, fichiers) {
  if (!vue) return Promise.reject({ code: 'hors_application' });
  return new Promise((ok, ko) => {
    const id = prochainId++;
    attentes.set(id, { ok, ko });
    const msg = { ...params, rid: id, action };
    fichiers ? vue.postMessageWithAdditionalObjects(msg, fichiers) : vue.postMessage(msg);
  });
}

// ---------------------------------------------------------------- 2. Petits outils d'affichage
const nf = (opts) => new Intl.NumberFormat(langueActuelle(), opts);
const fmtNombre = n => nf().format(n);
const fmtArgent = n => n == null ? '—' : '$' + nf({ maximumFractionDigits: 0 }).format(n);
const fmtPourcent = p => p == null ? '—' : nf({ maximumFractionDigits: 1 }).format(p) + ' %';
const fmtDate = s => s ? new Intl.DateTimeFormat(langueActuelle(), { dateStyle: 'medium', timeStyle: 'short' }).format(new Date(s)) : '—';
function fmtTemps(ms) {
  if (ms == null) return '—';
  const min = Math.floor(ms / 60000), h = Math.floor(min / 60), m = min % 60;
  const u = (v, unite) => nf({ style: 'unit', unit: unite, unitDisplay: 'narrow' }).format(v);
  return h ? `${u(h, 'hour')} ${u(m, 'minute')}` : u(m, 'minute');
}
const chiffres = s => Number(String(s).replace(/[^\d]/g, '') || 0);

function anneau(p, grand) {
  const v = Math.max(0, Math.min(100, p ?? 0));
  const el = document.createElement('span');
  el.className = 'anneau' + (grand ? ' grand' : '');
  el.innerHTML = `<svg viewBox="0 0 36 36"><circle class="fond" cx="18" cy="18" r="15" pathLength="100"/><circle class="val" cx="18" cy="18" r="15" pathLength="100"/></svg>
    <b>${p == null ? '—' : nf({ maximumFractionDigits: 0 }).format(v)}<small>${p == null ? '' : '%'}</small></b>`;
  requestAnimationFrame(() => requestAnimationFrame(() => { el.querySelector('.val').style.strokeDashoffset = 100 - v; }));
  return el;
}

function toast(texte, genre = '', detail) {
  const el = document.createElement('div');
  el.className = 'toast ' + genre;
  el.innerHTML = esc(texte) + (detail ? `<small>${esc(detail)}</small>` : '');
  $('#toasts').append(el);
  setTimeout(() => { el.classList.add('part'); setTimeout(() => el.remove(), 400); }, genre === 'erreur' ? 7000 : 3800);
}
function erreur(e) {
  if (e?.code === 'hors_application') { toast('Microsoft Edge WebView2', 'erreur'); return; }
  const cle = 'err.' + (e?.code ?? 'defaut');
  const txt = t(cle);
  toast(txt === cle ? t('err.defaut') : txt, 'erreur', e?.detail);
}

async function avecChargeur(texte, f) {
  const c = $('#chargeur');
  $('#chargeur-txt').textContent = texte;
  const minuterie = setTimeout(() => { c.hidden = false; }, 120);
  try { return await f(); }
  finally { clearTimeout(minuterie); c.hidden = true; }
}

/** Fenêtre modale ; rend la valeur du bouton choisi (null si fermée). */
function modale(titre, corps, actions) {
  return new Promise(ok => {
    const m = $('#modale');
    $('#modale-titre').textContent = titre;
    $('#modale-corps').innerHTML = corps;
    const zone = $('#modale-actions');
    zone.innerHTML = '';
    const fermer = v => { m.hidden = true; document.removeEventListener('keydown', clavier); ok(v); };
    const clavier = e => { if (e.key === 'Escape') fermer(null); };
    for (const a of actions) {
      const b = document.createElement('button');
      b.className = 'btn ' + (a.cls ?? '');
      b.textContent = a.txt;
      b.onclick = () => fermer(a.val);
      zone.append(b);
    }
    m.onclick = e => { if (e.target === m) fermer(null); };
    document.addEventListener('keydown', clavier);
    m.hidden = false;
    zone.lastChild?.focus();
  });
}
const confirmer = (titre, texte, oui = t('confirmer'), cls = 'principal') =>
  modale(titre, `<p>${esc(texte)}</p>`, [{ txt: t('annuler'), val: false }, { txt: oui, cls, val: true }]);

// ---------------------------------------------------------------- 3. Navigation entre écrans
let ecran = 'accueil';
let origine = 'accueil';   // écran d'où l'éditeur a été ouvert
function aller(nom) {
  ecran = nom;
  $$('.ecran').forEach(e => e.classList.toggle('actif', e.id === 'ecran-' + nom));
  document.body.classList.toggle('intro', nom === 'accueil');
}

$$('[data-retour]').forEach(b => b.addEventListener('click', retour));
$('#btn-maison').addEventListener('click', async () => { if (await quitterEditeur()) aller('accueil'); });

async function retour() {
  if (ecran === 'editeur') { if (await quitterEditeur()) aller(origine); }
  else aller('accueil');
}

async function quitterEditeur() {
  if (ecran !== 'editeur' || !etat) return true;
  if (etat.enAttente && !await confirmer(t('quitter.titre'), t('quitter.texte'), t('fermer'), 'danger')) return false;
  await appel('fermer').catch(() => {});
  etat = null;
  return true;
}

// ---------------------------------------------------------------- 4. Accueil : cartes inclinées
$$('.carte-plat').forEach(c => {
  c.addEventListener('pointermove', e => {
    if (c.classList.contains('bientot')) return;
    const r = c.getBoundingClientRect(), x = (e.clientX - r.left) / r.width, y = (e.clientY - r.top) / r.height;
    c.style.setProperty('--ry', `${(x - .5) * 14}deg`);
    c.style.setProperty('--rx', `${(.5 - y) * 12}deg`);
    c.style.setProperty('--mx', `${x * 100}%`);
    c.style.setProperty('--my', `${y * 100}%`);
  });
  c.addEventListener('pointerleave', () => { c.style.setProperty('--rx', '0deg'); c.style.setProperty('--ry', '0deg'); });
});
// L'écran d'import sert à la Xbox et à la PS5 : seuls ses textes changent.
function ecranImport(plat) {
  for (const [sel, cle] of [['#ecran-xbox .titre-ecran', 'titre'], ['#ecran-xbox .sous-ecran', 'texte'], ['#ecran-xbox [data-t$=".aide"]', 'aide']]) {
    const el = $(sel);
    if (!el) continue;
    el.dataset.t = plat + '.' + cle;
    el.textContent = t(el.dataset.t);
  }
  aller('xbox');
}
$('[data-plat="xbox"]').addEventListener('click', () => ecranImport('xbox'));
$('[data-plat="ps5"]').addEventListener('click', () => ecranImport('ps5'));
$('[data-plat="pc"]').addEventListener('click', () => { aller('pc'); chercherPc(); });

// ---------------------------------------------------------------- 5. Xbox : glisser-déposer ou import
const depot = $('#depot');
let profondeur = 0;
document.addEventListener('dragover', e => e.preventDefault());
document.addEventListener('dragenter', e => {
  e.preventDefault();
  if (ecran === 'accueil') aller('xbox');
  if (ecran !== 'xbox') return;
  profondeur++;
  depot.classList.add('survol');
  $('#depot-txt').textContent = t('xbox.lacher');
});
document.addEventListener('dragleave', () => {
  if (--profondeur > 0) return;
  profondeur = 0;
  depot.classList.remove('survol');
  $('#depot-txt').textContent = t('xbox.deposer');
});
document.addEventListener('drop', e => {
  e.preventDefault();
  profondeur = 0;
  depot.classList.remove('survol');
  $('#depot-txt').textContent = t('xbox.deposer');
  if (ecran !== 'xbox' || !e.dataTransfer?.files?.length) return;
  ouvrirAvec(() => appel('deposer', {}, [e.dataTransfer.files[0]]), 'xbox');
});
$('#btn-choisir').addEventListener('click', () => ouvrirAvec(() => appel('choisirFichier'), 'xbox'));

// ---------------------------------------------------------------- 6. PC : recherche et liste des slots
let slots = null;
async function chercherPc(action = 'chercherPc') {
  $('#pc-radar').hidden = false;
  $('#pc-vide').hidden = true;
  $('#slots').innerHTML = '';
  $('#pc-compte').textContent = '';
  const debut = performance.now();
  try {
    const r = await appel(action);
    if (r.annule) { if (slots) dessinerSlots(); else $('#pc-radar').hidden = true; return; }
    await new Promise(f => setTimeout(f, Math.max(0, 1100 - (performance.now() - debut))));
    slots = r;
    dessinerSlots();
  } catch (e) {
    $('#pc-radar').hidden = true;
    if (slots) dessinerSlots(); else $('#pc-vide').hidden = false;
    erreur(e);
  }
}
$('#btn-relancer').addEventListener('click', () => chercherPc());
$('#btn-dossier').addEventListener('click', () => chercherPc('ajouterDossier'));

function dessinerSlots() {
  if (!slots) return;
  $('#pc-radar').hidden = true;
  $('#pc-jeu').hidden = !slots.jeuOuvert;
  const liste = [...slots.slots].sort((a, b) => (b.date ?? '').localeCompare(a.date ?? ''));
  $('#pc-vide').hidden = liste.length > 0;
  $('#pc-compte').textContent = liste.length ? t('pc.n', liste.length) : '';
  const zone = $('#slots');
  zone.innerHTML = '';
  liste.forEach((s, i) => {
    const b = document.createElement('button');
    b.type = 'button';
    b.className = 'slot' + (s.erreur ? ' erreur' : '');
    b.style.animationDelay = `${i * 70}ms`;
    if (s.erreur) {
      b.innerHTML = `<div class="slot-corps"><span class="slot-type">${esc(s.conteneur)}</span>
        <strong class="slot-mission">${esc(t('slot.illisible'))}</strong><div class="slot-infos">${esc(s.erreur)}</div></div>`;
      b.disabled = true;
    } else {
      b.append(anneau(s.histoire));
      const corps = document.createElement('div');
      corps.className = 'slot-corps';
      corps.innerHTML = `<span class="slot-type">${esc(s.auto ? t('slot.auto') : t('slot.manuelle'))}</span>
        <strong class="slot-mission" title="${esc(s.titre)}">${esc(s.mission || s.titre)}</strong>
        <div class="slot-infos">
          <span>${esc(t('slot.global'))} <b>${fmtPourcent(s.global)}</b></span>
          <span>${esc(t('slot.temps'))} <b>${fmtTemps(s.tempsMs)}</b></span>
          <span>${esc(t('slot.argent'))} <b>${fmtArgent(s.argent)}</b></span>
        </div>
        <div class="slot-pied"><span>${fmtDate(s.date)}</span><span class="slot-conteneur">${esc(s.conteneur)}</span></div>`;
      b.append(corps);
      b.addEventListener('click', () => ouvrirAvec(() => appel('ouvrir', { chemin: s.chemin }), 'pc'));
    }
    zone.append(b);
  });
}

// ---------------------------------------------------------------- 7. Éditeur
let etat = null;
let onglet = 'resume';

async function ouvrirAvec(f, depuis) {
  try {
    const r = await avecChargeur(t('ouverture'), f);
    if (!r || r.annule) return;
    etat = r;
    origine = depuis;
    statsFiltre = { q: '', p: 'tous', n: 200 };
    $('#stats-q').value = '';
    choisirOnglet('resume');
    rendreTout();
    aller('editeur');
  } catch (e) { erreur(e); }
}

$$('#onglets button').forEach(b => b.addEventListener('click', () => choisirOnglet(b.dataset.onglet)));
$('#ed-argent').addEventListener('click', () => choisirOnglet('argent'));
function choisirOnglet(nom) {
  onglet = nom;
  $$('#onglets button').forEach(b => b.classList.toggle('actif', b.dataset.onglet === nom));
  $$('.panneau').forEach(p => p.classList.toggle('actif', p.id === 'p-' + nom));
  $('.contenu').scrollTop = 0;
  // Ces écrans montrent les mêmes valeurs : redessinés à l'ouverture, ils sont toujours à jour.
  if (nom === 'modifs') rendreModifs();
  if (nom === 'activite') rendreActivite();
  if (nom === 'stats') rendreStats();
  if (nom === 'inventaire') rendreInventaire();
}

function rendreTout() {
  if (!etat) return;
  const r = etat.resume;
  $('#ed-anneau').replaceWith(Object.assign(anneau(r.histoire), { id: 'ed-anneau' }));
  $('#ed-sur').textContent = `${r.auto ? t('slot.auto') : t('slot.manuelle')} · ${r.plateforme === 'xbox' ? 'Xbox · PC' : 'PlayStation 5'}`;
  $('#ed-mission').textContent = r.mission || r.titre;
  $('#ed-date').textContent = fmtDate(r.date) + ' · ' + fmtTemps(r.tempsMs);
  const a = etat.argent?.ok ? etat.argent : null;
  $('#ed-argent').innerHTML = `<small>${esc(t('slot.argent'))}</small><strong>${fmtArgent(a ? a.poche + a.courant + a.epargne : r.argent)}</strong>`;
  $('#ed-jeu').hidden = !etat.jeuOuvert;
  rendreResume();
  rendreArgent();
  rendreActivite();
  rendrePersos();
  rendreStats();
  rendreInventaire();
  rendrePersonnages();
  rendreVehicules();
  rendreArbre();
  rendreModifs();
  majBarre();
}

/** Après une modification simple : la liste des changements et la barre suivent. */
function majModifs(r) {
  etat.modifs = r.modifs;
  etat.enAttente = r.enAttente;
  majBarre();
  if (onglet === 'modifs') rendreModifs();
}

function majBarre() {
  const n = etat.modifs.length;
  $('#barre-n').textContent = n || !etat.enAttente ? t('barre.n', n) : t('barre.structure');
  $('#barre-bas').classList.toggle('sale', etat.enAttente);
  $('#btn-annuler').disabled = $('#btn-enregistrer').disabled = !etat.enAttente;
  const p = $('#nb-modifs');
  p.hidden = !etat.enAttente;
  p.textContent = n || '•';
}

// 7.1 Résumé
function rendreResume() {
  const r = etat.resume, m = etat.meta ?? {};
  const p = $('#p-resume');
  // Valeur d'une statistique du menu, par son libellé anglais (et son personnage).
  const st = (re, perso = null) => etat.stats.find(s => s.e && re.test(cleStat(s.l)) && (!perso || s.p === perso));
  const val = (re, perso) => { const s = st(re, perso); return s ? Number(s.v) : null; };
  const tJason = val(/^TIME PLAYED AS JASON|^TIME PLAYED$/, 'Jason'), tLucia = val(/^TIME PLAYED AS LUCIA|^TIME PLAYED$/, 'Lucia');
  const dist = ['WALKING', 'RUNNING', 'SWIMMING', 'LAND VEHICLE', 'WATERCRAFT', 'AIRCRAFT']
    .reduce((n, x) => n + (val(new RegExp('^BY ' + x + '$')) ?? 0), 0);
  const a = etat.argent?.ok ? etat.argent : null;
  const total = a ? a.poche + a.courant + a.epargne : r.argent;
  const chiffre = (lib, v, icone, sous = '') => `<div class="chiffre"><span class="chiffre-icone"><svg viewBox="0 0 24 24"><path d="${icone}"/></svg></span>
    <div><small>${esc(lib)}</small><strong>${v}</strong>${sous ? `<em>${sous}</em>` : ''}</div></div>`;
  const nb = v => v == null ? '—' : fmtNombre(v);
  const part = v => v != null && r.tempsMs ? nf({ style: 'percent', maximumFractionDigits: 0 }).format(v / r.tempsMs) + ' ' + t('res.part') : '';

  const hub = { argent: fmtArgent(total), vehicules: nb(etat.vehicules?.length), stats: nb(etat.stats?.length),
    inventaire: nb((etat.objets?.length ?? 0) + (etat.armes?.length ?? 0)) };
  p.innerHTML = `
    <h3 class="hub-titre">${esc(t('hub.titre'))}</h3>
    <div class="hub">${['argent', 'vehicules', 'inventaire', 'persos', 'activite', 'stats', 'avance'].map((o, i) => `
      <button class="hub-carte" type="button" data-vers="${o}" style="animation-delay:${i * 50}ms">
        <span class="hub-icone"><svg viewBox="0 0 24 24">${$(`#onglets [data-onglet="${o}"] svg`).innerHTML}</svg></span>
        <strong>${esc(t('nav.' + o))}</strong><small>${esc(t('hub.d.' + o))}</small>${hub[o] ? `<b>${hub[o]}</b>` : ''}
      </button>`).join('')}
    </div>
    <div class="res-anneaux-ligne">
      <div class="res-anneaux"><figure></figure><figure></figure></div>
      <div class="res-temps">
        <div><small>${esc(t('slot.temps'))}</small><strong>${esc(fmtTemps(r.tempsMs))}</strong></div>
        <div class="barre-temps"><i style="--j:${tJason && r.tempsMs ? Math.min(100, 100 * tJason / r.tempsMs) : 0}%"></i></div>
        <div class="res-legende"><span class="j">${esc(t('res.jason'))} · ${esc(fmtTemps(tJason))}</span><span class="l">${esc(t('res.lucia'))} · ${esc(fmtTemps(tLucia))}</span></div>
      </div>
    </div>
    <div class="chiffres">
      ${chiffre(t('res.total'), fmtArgent(total), 'M12 3v18M17 7.5C16 6 14.3 5 12 5c-3 0-5 1.5-5 3.6 0 5 10 2.6 10 7.6 0 2-2 3.8-5 3.8-2.5 0-4.3-1-5.3-2.6',
        a ? `${esc(t('arg.poche'))} ${fmtArgent(a.poche)} · ${esc(t('arg.courant'))} ${fmtArgent(a.courant)} · ${esc(t('arg.epargne'))} ${fmtArgent(a.epargne)}` : '')}
      ${chiffre(t('res.gagne'), fmtArgent(val(/^TOTAL EARNED$/)), 'M4 19h16M6 15l4-4 3 3 5-6')}
      ${chiffre(t('res.distance'), dist ? nf({ maximumFractionDigits: 1 }).format(dist / 1000) + ' ' + esc(t('res.km')) : '—', 'M5 19c4 0 4-14 8-14s4 14 8 14')}
      ${chiffre(t('res.elim'), nb(val(/^ENEMIES KILLED$/, 'Histoire')), 'M12 3v4M12 17v4M3 12h4M17 12h4M7 12a5 5 0 1010 0 5 5 0 10-10 0')}
      ${chiffre(t('res.recherche'), nb(val(/^TIMES WANTED$/, 'Histoire')), 'M12 3l7 3v5c0 4.5-3 8.3-7 10-4-1.7-7-5.5-7-10V6z')}
      ${chiffre(t('res.morts'), nb(val(/^TOTAL DEATHS$/, 'Histoire')), 'M8 21v-3H6a2 2 0 01-2-2v-5a8 8 0 0116 0v5a2 2 0 01-2 2h-2v3zM9 12h.01M15 12h.01')}
    </div>
    <div class="res-sections"></div>`;
  p.querySelectorAll('[data-vers]').forEach(b => b.addEventListener('click', () => choisirOnglet(b.dataset.vers)));
  const [f1, f2] = p.querySelectorAll('.res-anneaux figure');
  f1.append(anneau(r.histoire, true)); f1.insertAdjacentHTML('beforeend', `<figcaption>${esc(t('slot.histoire'))}</figcaption>`);
  f2.append(anneau(r.global, true)); f2.insertAdjacentHTML('beforeend', `<figcaption>${esc(t('slot.global'))}</figcaption>`);

  const sections = p.querySelector('.res-sections');
  const section = (cle, icone, n, corps, ouvert = false) => {
    const d = document.createElement('details');
    d.className = 'res-sec';
    d.open = ouvert;
    d.innerHTML = `<summary><span class="theme-icone"><svg viewBox="0 0 24 24"><path d="${icone}"/></svg></span>
      <strong>${esc(t(cle))}</strong>${n != null ? `<em>${fmtNombre(n)}</em>` : ''}<svg class="fl" viewBox="0 0 24 24"><path d="M6 9l6 6 6-6"/></svg></summary>
      <div class="res-corps">${corps || `<p class="aide">${esc(t('res.aucun'))}</p>`}</div>`;
    sections.append(d);
  };
  const ligne = (lib, v, sous = '') => `<div class="res-ligne"><span>${esc(lib)}</span><b>${v}${sous ? `<small>${esc(sous)}</small>` : ''}</b></div>`;
  const valeurLisible = s => {
    const cle = cleStat(s.l), n = Number(s.v);
    const l = lecture(cle, s.v);
    if (l) return esc(l);
    if (!Number.isInteger(n) && /COMPLETION|ACCURACY|FOUND$|PLAYED$|CLEARED$|COMPLETED$/.test(cle)) return esc(fmtPourcent(n));
    return esc(Number.isFinite(n) ? nf({ maximumFractionDigits: 1 }).format(n) : s.v);
  };

  // Faits marquants : par thème, les plus fortes valeurs (hors préférés, qui sont des noms).
  const parTheme = new Map();
  for (const s of etat.stats) {
    if (!s.e || s.n || !(Number(s.v) > 0) || /\((Jason|Lucia)\)$/.test(s.l)) continue;
    const th = themeDe(cleStat(s.l));
    if (!parTheme.has(th)) parTheme.set(th, new Map());
    const m2 = parTheme.get(th), k = cleStat(s.l);
    if (!m2.has(k)) m2.set(k, s);
  }
  let faits = '';
  for (const th of [...THEMES.map(([k]) => k), 'autres']) {
    const liste = [...(parTheme.get(th)?.values() ?? [])].sort((x, y) => Number(y.v) - Number(x.v)).slice(0, 6);
    if (!liste.length) continue;
    faits += `<div class="res-bloc"><h4><svg viewBox="0 0 24 24"><path d="${ICONES_THEME[th]}"/></svg>${esc(t('act.cat.' + th))}</h4>
      ${liste.map(s => ligne(nomStat(s.l), valeurLisible(s))).join('')}</div>`;
  }
  section('res.sec.faits', ICONES_THEME.progression, null, faits ? `<div class="res-grille">${faits}</div>` : '', true);

  // Préférés : le jeu les range sous le code de l'objet, le serveur les a nommés.
  const vus = new Set();
  const favoris = etat.stats.filter(s => s.n && !/\((Jason|Lucia)\)$/.test(s.l) && !vus.has(cleStat(s.l)) && vus.add(cleStat(s.l)));
  section('res.sec.favoris', 'M12 21s-7-4.4-9.5-9A5.5 5.5 0 0112 6a5.5 5.5 0 019.5 6c-2.5 4.6-9.5 9-9.5 9z', favoris.length,
    favoris.length ? `<div class="res-grille fines">${favoris.map(s => `<div class="res-favori"><small>${esc(nomStat(s.l))}</small><strong>${esc(nomSujet(s.n))}</strong></div>`).join('')}</div>` : '');

  // Jason et Lucia.
  const pv = cle => etat.perso?.find(x => x.cle === cle)?.v;
  const persos = (etat.perso?.length || tJason != null) ? `<div class="res-grille">
    <div class="res-bloc">${ligne(t('res.jason'), esc(fmtTemps(tJason)), part(tJason))}${ligne(t('res.lucia'), esc(fmtTemps(tLucia)), part(tLucia))}</div>
    <div class="res-bloc">${['sante', 'santeMax', 'relation', 'niveauRelation'].filter(c => pv(c) != null)
      .map(c => ligne(t('perso.' + c), esc(nf({ maximumFractionDigits: 0 }).format(Number(pv(c)))))).join('')}</div></div>` : '';
  section('res.sec.persos', 'M16 11a4 4 0 10-8 0M4 21a8 8 0 0116 0', null, persos);

  // Garage.
  const v = etat.vehicules ?? [];
  section('res.sec.garage', ICONES_THEME.deplacements, v.length, v.length ? `<div class="res-puces">${v.map(x =>
    `<span class="res-puce${x.perso ? ' or' : ''}">${esc(x.modele)}${x.plaque ? `<i>${esc(x.plaque.trim())}</i>` : ''}</span>`).join('')}</div>` : '');

  // Inventaire, par famille, et armes.
  const fam = new Map();
  for (const o of etat.objets ?? []) fam.set(o.f, (fam.get(o.f) ?? 0) + Number(o.q || 0));
  const armes = etat.armes ?? [];
  section('res.sec.inv', 'M6 7h12l-1 13H7zM9 7a3 3 0 016 0', (etat.objets?.length ?? 0) + armes.length,
    (fam.size || armes.length) ? `<div class="res-grille"><div class="res-bloc">${[...fam].map(([f, q]) => ligne(t('inv.f.' + f), fmtNombre(q))).join('')}</div>
      ${armes.length ? `<div class="res-bloc">${armes.slice(0, 16).map(x => ligne(x.l, esc(t('arm.pieces', x.mods.filter(m => m.partie !== '?').length)), nomInv(x.inv))).join('')}</div>` : ''}</div>` : '');

  // Fiche technique.
  const ko = n => nf({ maximumFractionDigits: 1 }).format(n / 1024) + ' Ko';
  section('res.sec.fichier', 'M6 3h9l4 4v14H6zM14 3v5h5', null, `<div class="res-grille"><div class="res-bloc">
      ${ligne(t('res.f.plateforme'), esc(r.plateforme === 'xbox' ? 'Xbox Series X|S · PC' : 'PlayStation 5'))}
      ${ligne(t('res.f.format'), m.asav === 0 ? 'JSAV' : `ASAV v${esc(m.asav ?? '?')} · JSAV`)}
      ${ligne(t('res.f.version'), esc(m.version ?? '—'))}
      ${ligne(t('res.f.taille'), m.taille ? ko(m.taille) : '—')}
      ${ligne(t('res.f.jsav'), m.jsav ? ko(m.jsav) : '—')}
      ${ligne(t('res.f.blocs'), fmtNombre(m.blocs ?? 0))}
      ${ligne(t('res.f.copies'), fmtNombre(m.copies ?? 0))}
    </div><div class="res-bloc"><small class="res-petit">${esc(t('res.f.chemin'))}</small><p class="chemin">${esc(etat.fichier)}</p>
      <span class="ok-vert"><svg viewBox="0 0 24 24"><path d="M5 12l5 5L20 7"/></svg>${esc(t('res.integrite'))}</span>
      <div class="ligne-btns">
        <button class="btn" data-act="montrer" type="button">${esc(t('res.montrer'))}</button>
        <button class="btn" data-act="dossierCopies" type="button">${esc(t('res.copies'))}</button>
        <button class="btn" data-act="exporterJson" type="button">${esc(t('res.export'))}</button>
      </div></div></div>`);
  $$('#p-resume [data-act]').forEach(b => b.addEventListener('click', async () => {
    try {
      const r2 = await appel(b.dataset.act);
      if (r2?.chemin) toast(r2.chemin, 'ok');
    } catch (e) { erreur(e); }
  }));
}

// 7.2 Argent
function rendreArgent() {
  const p = $('#p-argent');
  const a = etat.argent;
  if (!a.ok) {
    p.innerHTML = `<h3>${esc(t('arg.titre'))}</h3><div class="alerte">${esc(t('arg.indispo'))}</div>`;
    return;
  }
  const comptes = [
    ['poche', t('arg.poche'), a.poche, a.maxPoche, null],
    ['courant', t('arg.courant'), a.courant, a.maxCourant, a.capaciteCourant],
    ['epargne', t('arg.epargne'), a.epargne, a.maxEpargne, a.capaciteEpargne]
  ];
  p.innerHTML = `<div class="tete-panneau"><span class="surtitre-panneau">BuckMe · ${esc(t('nav.argent'))}</span><h3>${esc(t('arg.titre'))}</h3><p class="aide">${esc(t('arg.texte'))}</p></div>
    <div class="comptes">${comptes.map(([cle, lib, val, max, cap], i) => `
      <div class="compte-carte" style="animation-delay:${i * 80}ms">
        <label for="a-${cle}">${esc(lib)}</label>
        <div class="saisie-argent"><span>$</span><input id="a-${cle}" data-cle="${cle}" data-max="${Math.max(max, val)}" inputmode="numeric" value="${fmtNombre(val)}"></div>
        <input class="curseur" type="range" min="0" max="${Math.max(max, val)}" step="1" value="${val}" data-pour="${cle}">
        <div class="compte-bas"><span>${esc(t('arg.limite', fmtArgent(max)))}${cap != null ? ' · ' + esc(t('arg.capacite', fmtArgent(cap))) : ''}</span>
          <button class="mini" type="button" data-max-pour="${cle}">${esc(t('arg.max'))}</button></div>
      </div>`).join('')}
    </div>
    <div class="total"><div><small>${esc(t('slot.argent'))}</small><br><strong id="a-total"></strong></div>
      <button class="btn principal" id="a-appliquer" type="button">${esc(t('arg.appliquer'))}</button></div>`;

  const total = () => {
    const s = ['poche', 'courant', 'epargne'].reduce((s, c) => s + chiffres($('#a-' + c).value), 0);
    $('#a-total').textContent = fmtArgent(s);
  };
  const poser = (cle, v) => {
    const champ = $('#a-' + cle);
    v = Math.max(0, Math.min(Number(champ.dataset.max), v));
    champ.value = fmtNombre(v);
    $(`[data-pour="${cle}"]`).value = v;
    total();
  };
  $$('#p-argent .saisie-argent input').forEach(c => {
    c.addEventListener('input', () => {
      const v = chiffres(c.value);
      $(`[data-pour="${c.dataset.cle}"]`).value = v;
      total();
    });
    c.addEventListener('change', () => poser(c.dataset.cle, chiffres(c.value)));
    c.addEventListener('focus', () => c.select());
  });
  $$('#p-argent .curseur').forEach(r => r.addEventListener('input', () => poser(r.dataset.pour, Number(r.value))));
  $$('#p-argent [data-max-pour]').forEach(b => b.addEventListener('click', () => poser(b.dataset.maxPour, Number($('#a-' + b.dataset.maxPour).dataset.max))));
  $('#a-appliquer').addEventListener('click', async () => {
    try {
      etat = await avecChargeur(t('chargement'), () => appel('argent', {
        poche: chiffres($('#a-poche').value), courant: chiffres($('#a-courant').value), epargne: chiffres($('#a-epargne').value)
      }));
      rendreTout();
      toast(t('arg.applique'), 'ok');
    } catch (e) { erreur(e); }
  });
  total();
}

// 7.3 Édition d'une valeur (activité, statistiques, arbre) — même comportement partout.
function editeur(genre, valeur, modifie, envoyer) {
  if (genre === 'bool') {
    const bas = document.createElement('div');
    bas.className = 'bascule';
    const dessiner = v => {
      bas.innerHTML = '';
      for (const [val, lib] of [['true', t('val.vrai')], ['false', t('val.faux')]]) {
        const b = document.createElement('button');
        b.type = 'button';
        b.textContent = lib;
        b.classList.toggle('actif', v === val);
        b.onclick = async () => { if (v === val) return; const r = await envoyer(val); if (r) dessiner(r.valeur); };
        bas.append(b);
      }
    };
    dessiner(valeur);
    return bas;
  }
  const c = document.createElement('input');
  c.className = 'champ' + (modifie ? ' modifie' : '');
  c.value = genre === 'texte' ? JSON.parse(valeur) : valeur;
  c.spellcheck = false;
  let courant = c.value;
  const valider = async () => {
    if (c.value === courant) return;
    const r = await envoyer(c.value);
    if (!r) { c.classList.remove('refus'); void c.offsetWidth; c.classList.add('refus'); c.value = courant; return; }
    c.value = courant = genre === 'texte' ? JSON.parse(r.valeur) : r.valeur;
    c.classList.toggle('modifie', r.modifie);
  };
  c.addEventListener('keydown', e => { if (e.key === 'Enter') c.blur(); if (e.key === 'Escape') { c.value = courant; c.blur(); } });
  c.addEventListener('change', valider);
  return c;
}

async function envoyerStat(i, valeur) {
  try {
    const r = await appel('stat', { i, valeur: String(valeur) });
    const s = etat.stats[i];
    s.v = r.valeur; s.m = r.modifie;
    const act = etat.activite.find(a => a.stat === i);
    if (act) act.valeur = r.valeur;
    $$(`[data-stat="${i}"]`).forEach(c => { if (c !== document.activeElement) { c.value = r.valeur; c.classList.toggle('modifie', r.modifie); } });
    majModifs(r);
    return r;
  } catch (e) { erreur(e); return null; }
}

// 7.4 Activité : toutes les statistiques du menu du jeu, rangées par thème.
const THEMES = [
  ['progression', /COMPLETION|^TIME PLAYED|OPTIONAL TASKS|TASK REWARDS|CHALLENGES COMPLETED/],
  ['recherche', /WANTED|EVADED|ESCAPED|ARREST|RECOGNITION|SUSPECT|K9|HEAT AREAS|CRIMES REPORTED|CCTV/],
  ['braquages', /ROBBER|ROBBED|VAULT|SAFES|LOCKBOX|STICK UPS|SMASH|JOBS FULLY|CONVENIENCE|CASH REGISTERS|KEYS CLONED|GANG OPERATIONS|KINGFISHERS|STASH BAG/],
  ['morts', /DEATH/],
  ['combat', /KILL|INCAPACITAT|SHOTS|ACCURACY|TAKEDOWN|ARMOR|BASEBALL|GRENADE|WEAPON|COMBAT|DESTROYED|AMMU/],
  ['argent', /SPENT|EARNED|CASH|TIPS|COSTS|MONEY|TAKE|MADE FROM|FENCED|INVESTMENT|BUCKME|TOLLS|LOST ON|ROOM SERVICE|PAID FOR|MISC/],
  ['nature', /FISH|ANIMAL|SPECIES|BRET|MACKEREL|UNDERWATER/],
  ['deplacements', /VEHICLE|CARS|STOLEN|JACKED|HOTWIRED|AIRCRAFT|WATERCRAFT|AIRBOAT|BOTTCHER|RUGGER|BICYCLES|MOTORCYCLES|HELICOPTERS|PLANES|ATVS|RACE|HIT 'N' RUN|DISTANCE|SPEED|DRIVEN|FLOWN|REFUEL|RECHARGE|IMPOUND|PAY 'N'|GARAGE|TAXI|RYDEME|TRANSPORT|STUNT|^BY |GAS|MOD SHOP/],
  ['forme', /CARDIO|STRENGTH|FOCUS|HEALTH|STAMINA|WEIGHT|GYM|EXERCISE|MEDITATION|BUFF|OVERPOWER|FOOD|DRINK|SMOKED|VAPES|ZOMBIX|ADRENALINE|ALCOHOL|STATS|^BAR/],
  ['loisirs', /GOLF|POOL|BASKETBALL|VIDEO GAMES|DRONE|SHOOTING RANGE|RODGERS|HOLDING HANDS|TOGETHER|COLLECT|MAGAZINES|KENTON|WAINK|STYLES|MASKS|MEDALS|TATTOO|HAIR|CLOTHING|DISCOVER|FOUND/i]
];
const ICONES_THEME = {
  progression: 'M4 19h16M6 15l4-4 3 3 5-6', recherche: 'M12 3l7 3v5c0 4.5-3 8.3-7 10-4-1.7-7-5.5-7-10V6z',
  braquages: 'M4 7h16v12H4zM9 7V5h6v2M12 12v3', morts: 'M8 21v-3H6a2 2 0 01-2-2v-5a8 8 0 0116 0v5a2 2 0 01-2 2h-2v3zM9 12h.01M15 12h.01',
  combat: 'M12 3v4M12 17v4M3 12h4M17 12h4M7 12a5 5 0 1010 0 5 5 0 10-10 0', argent: 'M12 3v18M17 7.5C16 6 14.3 5 12 5c-3 0-5 1.5-5 3.6 0 5 10 2.6 10 7.6 0 2-2 3.8-5 3.8-2.5 0-4.3-1-5.3-2.6',
  nature: 'M3 12c4-6 12-6 16 0-4 6-12 6-16 0zM19 12l3-3v6zM8 11h.01', deplacements: 'M5 16h14l-1.5-5.5A2 2 0 0015.6 9H8.4a2 2 0 00-1.9 1.5zM3 16h18v3H3zM7 19v2M17 19v2',
  forme: 'M6 8v8M18 8v8M3 10v4M21 10v4M6 12h12', loisirs: 'M12 3l2.6 5.6 6 .7-4.5 4.1 1.2 6L12 16.5 6.7 19.4l1.2-6L3.4 9.3l6-.7z',
  autres: 'M5 12h.01M12 12h.01M19 12h.01'
};
const themeDe = l => (THEMES.find(([, r]) => r.test(l)) ?? ['autres'])[0];
const ORDRE_PERSOS = ['Jason', 'Lucia', 'Histoire'];
let actRecherche = '';
const actOuverts = new Set(['progression']);

/** Aide de lecture sous une valeur : durées (le jeu compte en millisecondes) et sommes d'argent. */
function lecture(l, v) {
  const n = Number(v);
  if (!Number.isFinite(n) || n === 0) return '';
  if (/TIME|DURATION/.test(l) && n >= 60000) return fmtTemps(n);
  if (/SPENT|EARNED|CASH|TIPS|COSTS|MONEY|TAKE|MADE FROM|INTEREST|DEPOSITS|FUNDS|VALUE/.test(l)) return fmtArgent(n);
  return '';
}

function champStat(s) {
  const c = editeur(s.g, s.v, s.m, v => envoyerStat(s.i, v).then(r => {
    if (r) { const a = c.parentElement?.querySelector('.lecture'); if (a) a.textContent = lecture(cleStat(s.l), r.valeur); }
    return r;
  }));
  if (c.tagName === 'INPUT') c.dataset.stat = s.i;
  return c;
}

function rendreActivite() {
  const p = $('#p-activite');
  if (!etat) return;
  // Lignes : un libellé, une valeur par personnage (un libellé répété pour le même personnage ouvre une ligne de plus).
  const themes = new Map();
  for (const s of etat.stats) {
    if (!s.e) continue;
    const cle = cleStat(s.l), nom = nomStat(s.l);
    if (actRecherche && !nom.toLowerCase().includes(actRecherche) && !cle.toLowerCase().includes(actRecherche)) continue;
    const th = themeDe(cle);
    if (!themes.has(th)) themes.set(th, new Map());
    const lignes = themes.get(th);
    let k = 0;
    while (lignes.get(cle + '#' + k)?.cellules[s.p]) k++;
    const id = cle + '#' + k;
    if (!lignes.has(id)) lignes.set(id, { cle, nom, cellules: {} });
    lignes.get(id).cellules[s.p] = s;
  }
  const total = [...themes.values()].reduce((n, l) => n + [...l.values()].reduce((m, x) => m + Object.keys(x.cellules).length, 0), 0);

  p.innerHTML = `<div class="tete-panneau"><span class="surtitre-panneau">${esc(t('act.n', fmtNombre(total)))}</span><h3>${esc(t('act.titre'))}</h3>
    <p class="aide">${esc(t('act.texte'))}</p></div>
    <div class="activite"></div>
    <label class="recherche act-recherche"><svg viewBox="0 0 24 24"><circle cx="11" cy="11" r="7"/><path d="M20 20l-4-4"/></svg><input type="search" value="${esc(actRecherche)}" placeholder="${esc(t('stats.chercher'))}"></label>
    <div class="themes"></div>`;

  // En bref : les quatre compteurs les plus parlants, en grand.
  const zone = p.querySelector('.activite');
  etat.activite.forEach((a, i) => {
    const s = etat.stats[a.stat];
    if (!s) return;
    const d = document.createElement('div');
    d.className = 'act';
    d.style.animationDelay = `${i * 60}ms`;
    d.innerHTML = `<label>${esc(t('act.' + a.id))}</label>`;
    const c = champStat(s);
    c.classList.add('gros');
    d.append(c);
    zone.append(d);
  });

  const saisie = p.querySelector('.act-recherche input');
  saisie.addEventListener('input', () => {
    clearTimeout(minuterieQ);
    minuterieQ = setTimeout(() => {
      actRecherche = saisie.value.trim().toLowerCase();
      const pos = saisie.selectionStart;
      rendreActivite();
      const n = $('#p-activite .act-recherche input');
      n.focus(); n.setSelectionRange(pos, pos);
    }, 220);
  });

  const conteneur = p.querySelector('.themes');
  if (!themes.size) { conteneur.innerHTML = `<p class="aide">${esc(t('act.vide'))}</p>`; return; }
  const ordre = [...THEMES.map(([k]) => k), 'autres'].filter(k => themes.has(k));
  ordre.forEach((th, i) => {
    const lignes = [...themes.get(th).values()].sort((a, b) => a.nom.localeCompare(b.nom, langueActuelle()));
    const persos = [...new Set(lignes.flatMap(l => Object.keys(l.cellules)))]
      .sort((a, b) => (ORDRE_PERSOS.indexOf(a) + 1 || 9) - (ORDRE_PERSOS.indexOf(b) + 1 || 9));
    const sec = document.createElement('section');
    sec.className = 'theme' + (actOuverts.has(th) || actRecherche ? ' ouvert' : '');
    sec.style.animationDelay = `${i * 50}ms`;
    sec.innerHTML = `<button class="theme-tete" type="button">
        <span class="theme-icone"><svg viewBox="0 0 24 24"><path d="${ICONES_THEME[th]}"/></svg></span>
        <strong>${esc(t('act.cat.' + th))}</strong><em>${fmtNombre(lignes.length)}</em>
        <svg class="fl" viewBox="0 0 24 24"><path d="M6 9l6 6 6-6"/></svg></button>
      <div class="theme-corps"><div class="table-act" style="--colonnes:${persos.length}">
        <div class="ligne-act entete"><span>${esc(t('stats.libelle'))}</span>${persos.map(x => `<span>${esc(nomPerso(x))}</span>`).join('')}</div>
      </div></div>`;
    const table = sec.querySelector('.table-act');
    let rempli = false;
    const remplir = () => {
      if (rempli) return;
      rempli = true;
      const frag = document.createDocumentFragment();
      for (const l of lignes) {
        const d = document.createElement('div');
        d.className = 'ligne-act';
        d.innerHTML = `<span class="lib" title="${esc(l.cle)}">${esc(l.nom)}</span>`;
        for (const x of persos) {
          const cel = document.createElement('span');
          cel.className = 'cellule';
          const s = l.cellules[x];
          if (s) { cel.append(champStat(s)); cel.insertAdjacentHTML('beforeend', `<small class="lecture">${esc(lecture(l.cle, s.v))}</small>`); }
          else cel.innerHTML = '<span class="neant">—</span>';
          d.append(cel);
        }
        frag.append(d);
      }
      table.append(frag);
    };
    if (sec.classList.contains('ouvert')) remplir();
    sec.querySelector('.theme-tete').addEventListener('click', () => {
      const ouvert = sec.classList.toggle('ouvert');
      ouvert ? actOuverts.add(th) : actOuverts.delete(th);
      if (ouvert) remplir();
    });
    conteneur.append(sec);
  });
}

// 7.5 Statistiques
let statsFiltre = { q: '', p: 'tous', n: 200 };
const PERSOS = ['tous', 'ecran', 'Jason', 'Lucia', 'Histoire', 'autres'];
function rendrePersos() {
  const z = $('#stats-perso');
  z.innerHTML = '';
  for (const p of PERSOS) {
    const b = document.createElement('button');
    b.type = 'button';
    b.textContent = p === 'tous' ? t('stats.tous') : p === 'ecran' ? t('stats.ecran') : p === 'Histoire' ? t('stats.histoire') : p === 'autres' ? t('stats.autres') : p;
    b.classList.toggle('actif', statsFiltre.p === p);
    b.onclick = () => { statsFiltre.p = p; statsFiltre.n = 200; rendrePersos(); rendreStats(); };
    z.append(b);
  }
}
let minuterieQ;
$('#stats-q').addEventListener('input', e => {
  clearTimeout(minuterieQ);
  minuterieQ = setTimeout(() => { statsFiltre.q = e.target.value.trim().toLowerCase(); statsFiltre.n = 200; rendreStats(); }, 160);
});
$('#stats-plus').addEventListener('click', () => { statsFiltre.n += 400; rendreStats(); });

function statsFiltrees() {
  const { q, p } = statsFiltre;
  return etat.stats.filter(s =>
    (p === 'tous' || (p === 'ecran' ? s.e : p === 'autres' ? !['Jason', 'Lucia', 'Histoire'].includes(s.p) : s.p === p)) &&
    (!q || s.l.toLowerCase().includes(q) || nomStat(s.l).toLowerCase().includes(q)));
}
// Propriétaire d'une statistique : Jason, Lucia, l'histoire, ou un contexte (« withPartnerFreeRoam » = à deux, en balade).
const nomPerso = p => p === 'Histoire' ? t('stats.histoire') : /partner/i.test(p) ? t('stats.duo')
  : /^[a-z]/.test(p) ? p.replace(/([a-z])([A-Z])/g, '$1 $2').replace(/^./, c => c.toUpperCase()) : p;
function rendreStats() {
  if (!etat) return;
  const liste = statsFiltrees();
  const vus = liste.slice(0, statsFiltre.n);
  $('#stats-compte').textContent = t('stats.n', fmtNombre(vus.length), fmtNombre(liste.length));
  const z = $('#stats-liste');
  z.innerHTML = `<div class="ligne-stat entete"><span>${esc(t('stats.libelle'))}</span><span>${esc(t('stats.perso'))}</span><span>${esc(t('stats.valeur'))}</span></div>`;
  const frag = document.createDocumentFragment();
  for (const s of vus) {
    const l = document.createElement('div');
    l.className = 'ligne-stat';
    l.innerHTML = `<span class="lib${s.e ? ' jeu' : ''}" title="${esc(s.l)}">${esc(nomStat(s.l))}</span><span class="perso">${esc(nomPerso(s.p))}</span>`;
    l.append(champStat(s));
    frag.append(l);
  }
  z.append(frag);
  $('#stats-plus').hidden = vus.length >= liste.length;
}

// 7.6 Véhicules : plaque modifiable, photos du modèle sur internet.
function rendreVehicules() {
  const p = $('#p-vehicules');
  const sources = etat.vehicules.filter(v => v.remplace);
  p.innerHTML = `<div class="tete-panneau"><span class="surtitre-panneau">${esc(t('nav.vehicules'))}</span><h3>${esc(t('veh.titre'))}</h3>
    <p class="aide">${esc(t('veh.texte'))}</p></div>` + (etat.vehicules.length ? `<div class="filtres">
      <label class="recherche"><svg viewBox="0 0 24 24"><circle cx="11" cy="11" r="7"/><path d="M20 20l-4-4"/></svg><input id="veh-q" type="search" placeholder="${esc(t('veh.chercher'))}"></label>
      <div class="puces" id="veh-f">${[['tous', t('stats.tous')], ['perso', t('veh.perso')], ['suivi', t('veh.suivi')]].map(([k, l], n) => `<button type="button" data-f="${k}"${n ? '' : ' class="actif"'}>${esc(l)}</button>`).join('')}</div>
    </div><p class="aide" id="veh-rien" hidden>${esc(t('veh.rien'))}</p><div class="vehicules">${etat.vehicules.map((v, i) => `
    <article class="vehicule${v.perso ? ' perso' : ''}" data-q="${esc((v.modele + ' ' + (v.plaque ?? '')).toLowerCase())}" style="animation-delay:${i * 90}ms">
      <div class="vehicule-scene">${PHOTOS.has(v.h) ? `<img class="photo-veh" src="img/vehicles/${v.h}.jpg" alt="" loading="lazy">` : ''}<svg class="silhouette" viewBox="0 0 120 44"><path d="M8 32c0-6 4-9 10-10l14-8c4-2 8-3 13-3h24c6 0 10 2 14 6l8 6c8 1 14 3 17 6 2 2 2 4 2 7v2h-8a9 9 0 00-18 0H40a9 9 0 00-18 0H10c-1-2-2-4-2-6z"/><circle cx="31" cy="34" r="7"/><circle cx="92" cy="34" r="7"/></svg></div>
      <div class="vehicule-corps">
        <span class="etiquette">${esc(v.perso ? t('veh.perso') : t('veh.suivi'))}</span>
        <strong>${esc(v.modele)}</strong>
        ${v.plaque ? `<label class="plaque"><small>Leonida</small><input data-veh="${v.i}" maxlength="8" spellcheck="false" value="${esc(v.plaque)}" title="${esc(t(v.plaqueModifiable ? 'veh.plaque.aide' : 'veh.plaque.monde'))}"${v.plaqueModifiable ? '' : ' disabled'}><em>Sunshine State</em></label>`
          : `<span class="sans-plaque">${esc(t('veh.sansPlaque'))}</span>`}
        ${v.actif && sources.length ? `<select class="champ" data-perso="${v.i}" title="${esc(t('veh.remplacer.titre'))}"><option value="">${esc(t('veh.remplacer'))}</option>
          ${sources.map(x => `<option value="${x.i}">${esc(x.modele + (x.plaque ? ' · ' + x.plaque : ''))}</option>`).join('')}</select>` : ''}
        ${v.cle ? `<button class="btn petit" data-garage="${v.i}" type="button"><svg viewBox="0 0 24 24"><path d="M14 6l4 4-8 8H6v-4zM12 8l4 4"/></svg>${esc(t('gar.pieces'))}<em class="beta">${esc(t('arm.beta'))}</em></button>` : ''}
      </div>
    </article>`).join('')}</div>` : `<p class="aide">${esc(t('veh.aucun'))}</p>`);
  let filtre = 'tous';
  const filtrer = () => {
    const q = ($('#veh-q')?.value ?? '').trim().toLowerCase();
    let n = 0;
    $$('#p-vehicules .vehicule').forEach(c => {
      const ok = (!q || c.dataset.q.includes(q)) && (filtre === 'tous' || (filtre === 'perso') === c.classList.contains('perso'));
      c.hidden = !ok; n += ok;
    });
    if ($('#veh-rien')) $('#veh-rien').hidden = n > 0;
  };
  $('#veh-q')?.addEventListener('input', filtrer);
  $$('#veh-f button').forEach(b => b.addEventListener('click', () => {
    filtre = b.dataset.f;
    $$('#veh-f button').forEach(x => x.classList.toggle('actif', x === b));
    filtrer();
  }));
  $$('#p-vehicules [data-garage]').forEach(b => b.addEventListener('click', () => ouvrirGarage(Number(b.dataset.garage))));
  $$('#p-vehicules select[data-perso]').forEach(sel => sel.addEventListener('change', async () => {
    const cible = etat.vehicules.find(x => x.i === Number(sel.dataset.perso));
    const source = etat.vehicules.find(x => x.i === Number(sel.value));
    if (!source || !await confirmer(t('veh.remplacer.titre'), t('veh.remplacer.texte', cible.modele, source.modele))) { sel.value = ''; return; }
    try { etat = await appel('personnel', { i: cible.i, source: source.i }); rendreTout(); toast(t('veh.remplacer.ok'), 'ok'); }
    catch (e) { sel.value = ''; erreur(e); }
  }));
  $$('#p-vehicules .photo-veh').forEach(img => img.addEventListener('load', () => img.closest('.vehicule-scene').classList.add('avec-photo')));
  $$('#p-vehicules [data-veh]').forEach(c => {
    const avant = c.value;
    c.addEventListener('input', () => { const pos = c.selectionStart; c.value = c.value.toUpperCase().replace(/[^A-Z0-9 ]/g, ''); c.setSelectionRange(pos, pos); });
    c.addEventListener('keydown', e => { if (e.key === 'Enter') c.blur(); if (e.key === 'Escape') { c.value = avant; c.blur(); } });
    c.addEventListener('change', async () => {
      const v = c.value.trim();
      if (v === avant.trim()) { c.value = avant; return; }
      if (!/^[A-Z0-9 ]{1,8}$/.test(v)) { c.value = avant; erreur({ code: 'plaque_invalide' }); return; }
      try { etat = await appel('plaque', { i: Number(c.dataset.veh), plaque: v }); rendreTout(); toast(t('veh.plaque.ok'), 'ok'); }
      catch (e) { c.value = avant; erreur(e); }
    });
  });
}

// Photos des véhicules livrées avec l'application (data/photos.txt : un hachage de modèle par ligne).
const PHOTOS = new Set();
async function chargerPhotos() {
  try { (await (await fetch('data/photos.txt')).text()).split(/\s+/).filter(Boolean).forEach(h => PHOTOS.add(h)); } catch { /* sans photos */ }
}

// Pièces d'un véhicule (bêta) : une liste par emplacement, la pièce posée ou « aucune ».
async function ouvrirGarage(i) {
  const v = etat.vehicules.find(x => x.i === i);
  let pieces;
  try { pieces = await appel('garage', { i }); } catch (e) { erreur(e); return; }
  const lignes = pieces.filter(p => p.pose || p.choix?.length);
  const nomPartie = p => { const k = 'gar.p.' + p; const l = t(k); return l !== k ? l : p.replace(/_/g, ' ').replace(/^./, c => c.toUpperCase()); };
  const corps = `<div class="garage"><p class="aide">${esc(t('gar.texte'))}</p>
    ${lignes.length ? lignes.map(p => {
      const opts = p.choix ?? [];
      const avec = p.pose && !opts.some(o => o.h === p.h) ? [{ h: p.h, l: p.l }, ...opts] : opts;
      return `<label class="piece${p.m ? ' modifie' : ''}"><span>${esc(nomPartie(p.partie))}</span>
        <select class="champ" data-partie="${esc(p.partie)}"${opts.length ? '' : ' disabled'}>${p.pose ? '' : `<option value="">${esc(t('gar.aucune'))}</option>`}
        ${avec.map(o => `<option value="${o.h}"${p.pose && o.h === p.h ? ' selected' : ''}>${esc(o.l)}</option>`).join('')}</select></label>`;
    }).join('') : `<p class="aide">${esc(t('gar.rien'))}</p>`}</div>`;
  const fin = modale(v.modele, corps, [{ txt: t('gar.fermer'), cls: 'principal', val: true }]);
  $$('.garage select').forEach(sel => sel.addEventListener('change', async () => {
    if (!sel.value) return;
    try {
      const r = await avecChargeur(t('chargement'), () => appel('piece', { i, partie: sel.dataset.partie, h: Number(sel.value) }));
      if (r.resume) { etat = r; rendreTout(); } else majModifs(r);
      sel.closest('.piece').classList.add('modifie');
      const vide = sel.querySelector('option[value=""]');
      if (vide) vide.hidden = true;
      toast(t('arm.change'), 'ok');
    } catch (e) { erreur(e); }
  }));
  await fin;
}

// 7.6 bis Inventaire : objets empilables, quantité et ajout.
const FAMILLES = ['munitions', 'boissons', 'nourriture', 'poche'];
const ICONES_FAMILLE = {
  munitions: 'M7 21V9l2-5 2 5v12zM13 21V9l2-5 2 5v12z', boissons: 'M7 3h10l-1 18H8zM7.5 9h9',
  nourriture: 'M12 6c-4-3-9 0-8 5 1 6 5 10 8 10s7-4 8-10c1-5-4-8-8-5zM12 6c0-2 1-3 3-4', poche: 'M5 8h14l-1 13H6zM9 8V6a3 3 0 016 0v2'
};
// 7.6 bis Armes : chaque arme et ses pièces, une liste déroulante par pièce.
const ICONE_ARME = 'M3 9h13l2-2h3v4h-3l-1 1v2l-2 1H9l-1 4H5l1-5H3z';
const famArme = cle => cle.split('_')[0];
const piecesCache = new Map();
const nomInv = i => etat?.persos?.[i] ?? t('inv.inv', i + 1);
const LIEUX = ['soi', 'range'];
function badgeLieu(a) {
  return `<span class="lieu lieu-${a.lieu === '?' ? 'inconnu' : a.lieu}">${esc(t('arm.lieu.' + a.lieu))}</span>`;
}
function carteArme(a, k) {
  const c = document.createElement('button');
  c.type = 'button';
  c.className = 'arme fam-' + famArme(a.cle) + (a.mods.some(m => m.m) || a.lieuModifie ? ' modifiee' : '');
  c.style.animationDelay = `${Math.min(k, 12) * 40}ms`;
  const pieces = a.mods.filter(m => m.partie !== '?');
  c.innerHTML = `<header><span class="arme-icone"><svg viewBox="0 0 24 24"><path d="${ICONE_ARME}"/></svg></span>
      <div><strong title="${esc(a.nom)}">${esc(a.l)}</strong><small>${esc(t('arm.fam.' + famArme(a.cle)) || '')} · ${esc(t('arm.pieces', pieces.length))}</small></div>
      ${badgeLieu(a)}<svg class="chevron" viewBox="0 0 24 24"><path d="M9 6l6 6-6 6"/></svg></header>`;
  c.addEventListener('click', () => ouvrirArme(a));
  return c;
}

// Fenêtre d'une arme : son emplacement (sur soi, rangée, dans un véhicule) et ses accessoires.
async function ouvrirArme(a) {
  const pieces = a.mods.filter(m => m.partie !== '?');
  const lieuFixe = !['soi', 'range'].includes(a.lieu);
  const choixLieu = lieuFixe ? `<p class="aide">${esc(t('arm.lieu.fixe'))}</p>`
    : `<div class="lieux">${LIEUX.map(l => `<button type="button" class="lieu-choix${a.lieu === l ? ' actif' : ''}" data-lieu="${l}"${l === 'soi' && !a.porte ? ' disabled' : ''}>
        <strong>${esc(t('arm.lieu.' + l))}</strong><small>${esc(t('arm.lieu.' + l + '.aide'))}</small></button>`).join('')}</div>
      ${a.porte ? '' : `<p class="aide">${esc(t('arm.lieu.long'))}</p>`}`;
  const fermee = modale(a.l, `<div class="fiche-arme fam-${famArme(a.cle)}">
      <div class="fiche-arme-tete"><span class="arme-icone"><svg viewBox="0 0 24 24"><path d="${ICONE_ARME}"/></svg></span>
        <div><strong>${esc(a.l)}</strong><small>${esc(t('arm.fam.' + famArme(a.cle)) || '')} · ${esc(nomInv(a.inv))}</small></div>${badgeLieu(a)}</div>
      <h6>${esc(t('arm.lieu'))}</h6>${choixLieu}
      <h6>${esc(t('arm.accessoires'))}</h6>
      <div class="arme-pieces">${pieces.length ? '' : `<p class="aide">${esc(t('arm.sans'))}</p>`}</div></div>`,
    [{ txt: t('fermer'), cls: 'principal', val: true }]);
  const corps = $('#modale-corps');
  corps.querySelectorAll('.lieu-choix').forEach(b => b.addEventListener('click', async () => {
    if (b.disabled || b.classList.contains('actif')) return;
    try {
      const r = await appel('lieuArme', { i: a.i, lieu: b.dataset.lieu });
      a.lieu = b.dataset.lieu; a.lieuModifie = r.modifie;
      corps.querySelectorAll('.lieu-choix').forEach(x => x.classList.toggle('actif', x === b));
      corps.querySelector('.fiche-arme-tete .lieu').outerHTML = badgeLieu(a);
      majModifs(r);
      toast(t('arm.lieu.change'), 'ok');
    } catch (e) { erreur(e); }
  }));
  const z = corps.querySelector('.arme-pieces');
  for (const m of pieces) {
    const l = document.createElement('label');
    l.className = 'piece' + (m.m ? ' modifie' : '');
    l.innerHTML = `<span>${esc(t('arm.p.' + m.partie))}</span><select class="champ"><option value="${m.h}">${esc(m.l)}</option></select>`;
    const sel = l.querySelector('select');
    // La liste des pièces possibles n'est demandée qu'au premier usage.
    const charger = async () => {
      if (sel.dataset.charge) return;
      sel.dataset.charge = '1';
      const cle = a.cle + '|' + m.partie;
      try {
        if (!piecesCache.has(cle)) piecesCache.set(cle, await appel('accessoires', { i: a.i, partie: m.partie }));
        const liste = piecesCache.get(cle);
        if (!liste.some(x => x.h === m.h)) liste.unshift({ h: m.h, l: m.l });
        sel.innerHTML = liste.map(x => `<option value="${x.h}"${x.h === m.h ? ' selected' : ''}>${esc(x.l)}</option>`).join('');
      } catch (e) { erreur(e); }
    };
    sel.addEventListener('pointerdown', charger);
    sel.addEventListener('focus', charger);
    sel.addEventListener('change', async () => {
      try {
        const r = await appel('accessoire', { i: a.i, ligne: m.ligne, h: Number(sel.value) });
        m.h = Number(sel.value); m.l = sel.selectedOptions[0].textContent; m.m = r.modifie;
        l.classList.toggle('modifie', !!r.modifie);
        majModifs(r);
        toast(t('arm.change'), 'ok');
      } catch (e) { erreur(e); sel.value = String(m.h); }
    });
    z.append(l);
  }
  await fermee;
  rendreInventaire();
}

let catalogueArmes = null;
async function donnerArme() {
  try { catalogueArmes ??= await appel('catalogueArmes'); } catch (e) { erreur(e); return; }
  const invs = etat.inventaires;
  const options = inv => {
    const pris = new Set((etat.armes ?? []).filter(a => a.inv === inv).map(a => a.cle));
    const groupes = new Map();
    for (const c of catalogueArmes) {
      if (pris.has(c.cle)) continue;
      const f = famArme(c.cle);
      if (!groupes.has(f)) groupes.set(f, []);
      groupes.get(f).push(c);
    }
    return [...groupes].sort((x, y) => t('arm.fam.' + x[0]).localeCompare(t('arm.fam.' + y[0]), langueActuelle()))
      .map(([f, l]) => `<optgroup label="${esc(t('arm.fam.' + f))}">${l.sort((x, y) => x.l.localeCompare(y.l, langueActuelle()))
        .map(c => `<option value="${c.h}">${esc(c.l)}</option>`).join('')}</optgroup>`).join('');
  };
  const choix = modale(t('arm.donner.titre'), `<div class="formulaire">
      <p class="aide">${esc(t('arm.donner.texte'))}</p>
      <label>${esc(t('inv.dans'))}<select id="da-inv">${invs.map(i => `<option value="${i}">${esc(nomInv(i))}</option>`).join('')}</select></label>
      <label>${esc(t('arm.arme'))}<select id="da-arme"></select></label>
      <label>${esc(t('arm.lieu'))}<select id="da-lieu"></select></label>
      <p class="aide" id="da-aide"></p></div>`,
    [{ txt: t('annuler'), val: false }, { txt: t('arm.donner'), cls: 'principal', val: true }]);
  const selInv = $('#da-inv'), selArme = $('#da-arme'), selLieu = $('#da-lieu'), aide = $('#da-aide');
  const majLieu = () => {
    const c = catalogueArmes.find(x => String(x.h) === selArme.value);
    const porte = c && ['pistol', 'revolver', 'melee', 'tool', 'sports'].includes(famArme(c.cle));
    selLieu.innerHTML = LIEUX.filter(l => porte || l !== 'soi').map(l => `<option value="${l}">${esc(t('arm.lieu.' + l))}</option>`).join('');
    aide.textContent = !selArme.options.length ? t('arm.rien') : porte ? '' : t('arm.lieu.long');
  };
  const maj = () => { selArme.innerHTML = options(Number(selInv.value)); majLieu(); };
  selInv.onchange = maj;
  selArme.onchange = majLieu;
  maj();
  if (!await choix || !selArme.value) return;
  try {
    etat = await avecChargeur(t('chargement'), () => appel('donnerArme', { inv: Number(selInv.value), h: Number(selArme.value), lieu: selLieu.value }));
    rendreTout();
    toast(t('arm.donnee'), 'ok');
  } catch (e) { erreur(e); }
}

let catalogue = null;
function rendreInventaire() {
  const p = $('#p-inventaire');
  if (!etat) return;
  const objets = etat.objets ?? [];
  p.innerHTML = `<div class="tete-panneau"><span class="surtitre-panneau">${esc(t('nav.inventaire'))}</span><h3>${esc(t('inv.titre'))}</h3>
    <p class="aide">${esc(t('inv.texte'))}</p></div>
    <div class="ligne-btns haut"><button class="btn principal" id="inv-ajouter" type="button"${etat.inventaires?.length ? '' : ' disabled'}>
      <svg viewBox="0 0 24 24"><path d="M12 5v14M5 12h14"/></svg>${esc(t('inv.ajouter'))}</button>
      <button class="btn" id="inv-arme" type="button"${etat.armes?.length ? '' : ' disabled'}><svg viewBox="0 0 24 24"><path d="${ICONE_ARME}"/></svg>${esc(t('arm.donner'))}<em class="beta">${esc(t('arm.beta'))}</em></button></div>
    <div class="inventaires"></div>`;
  const z = p.querySelector('.inventaires');
  if (!objets.length && !etat.armes?.length) z.innerHTML = `<p class="aide">${esc(t('inv.vide'))}</p>`;
  for (const inv of etat.inventaires ?? []) {
    const bloc = document.createElement('section');
    bloc.className = 'inventaire';
    bloc.innerHTML = `<h4><span>${String(inv + 1).padStart(2, '0')}</span>${esc(nomInv(inv))}</h4>`;
    const armes = (etat.armes ?? []).filter(x => x.inv === inv);
    if (armes.length) {
      const grp = document.createElement('div');
      grp.className = 'famille armes-famille';
      grp.innerHTML = `<h5><svg viewBox="0 0 24 24"><path d="${ICONE_ARME}"/></svg>${esc(t('arm.titre'))}</h5><div class="armes"></div>`;
      armes.forEach((x, k) => grp.lastElementChild.append(carteArme(x, k)));
      bloc.append(grp);
    }
    for (const f of FAMILLES) {
      const liste = objets.filter(o => o.inv === inv && o.f === f).sort((a, b) => nomObjet(a.l).localeCompare(nomObjet(b.l), langueActuelle()));
      if (!liste.length) continue;
      const grp = document.createElement('div');
      grp.className = 'famille';
      grp.innerHTML = `<h5><svg viewBox="0 0 24 24"><path d="${ICONES_FAMILLE[f]}"/></svg>${esc(t('inv.f.' + f))}</h5><div class="objets"></div>`;
      const grille = grp.querySelector('.objets');
      liste.forEach((o, k) => {
        const c = document.createElement('div');
        c.className = 'objet f-' + f;
        c.style.animationDelay = `${Math.min(k, 12) * 35}ms`;
        c.innerHTML = `<span class="objet-nom" title="${esc(o.nom)}">${esc(nomObjet(o.l))}</span><small>${esc(t('inv.max', fmtNombre(o.max)))}</small>`;
        const champ = editeur('nombre', o.q, o.m, async v => {
          const n = Number(v);
          if (!Number.isInteger(n) || n < 0 || n > o.max) return null;
          try { const r = await appel('objet', { i: o.i, valeur: String(n) }); o.q = r.valeur; o.m = r.modifie; majModifs(r); return r; }
          catch (e) { erreur(e); return null; }
        });
        champ.classList.add('qte');
        c.append(champ);
        grille.append(c);
      });
      bloc.append(grp);
    }
    if (bloc.children.length > 1) z.append(bloc);
  }
  p.querySelector('#inv-ajouter').addEventListener('click', ajouterObjet);
  p.querySelector('#inv-arme').addEventListener('click', donnerArme);
}

async function ajouterObjet() {
  try { catalogue ??= await appel('catalogue'); } catch (e) { erreur(e); return; }
  const invs = etat.inventaires;
  const options = inv => FAMILLES.map(f => {
    const pris = new Set((etat.objets ?? []).filter(o => o.inv === inv).map(o => o.nom));
    const l = catalogue.filter(c => c.f === f && !pris.has(c.nom)).sort((a, b) => nomObjet(a.l).localeCompare(nomObjet(b.l), langueActuelle()));
    return l.length ? `<optgroup label="${esc(t('inv.f.' + f))}">${l.map(c => `<option value="${c.h}" data-max="${c.max}">${esc(nomObjet(c.l))}</option>`).join('')}</optgroup>` : '';
  }).join('');
  const choix = modale(t('inv.ajout.titre'), `<div class="formulaire">
      <label>${esc(t('inv.dans'))}<select id="aj-inv">${invs.map(i => `<option value="${i}">${esc(nomInv(i))}</option>`).join('')}</select></label>
      <label>${esc(t('inv.objet'))}<select id="aj-objet"></select></label>
      <label>${esc(t('inv.quantite'))}<input id="aj-q" class="champ" inputmode="numeric" value="1"></label>
      <p class="aide" id="aj-aide"></p></div>`,
    [{ txt: t('annuler'), val: false }, { txt: t('inv.ajouter'), cls: 'principal', val: true }]);
  const selInv = $('#aj-inv'), selObj = $('#aj-objet'), q = $('#aj-q'), aide = $('#aj-aide');
  const majMax = () => { const m = selObj.selectedOptions[0]?.dataset.max; q.placeholder = m ? t('inv.max', m) : ''; };
  const maj = () => {
    selObj.innerHTML = options(Number(selInv.value));
    aide.textContent = selObj.options.length ? '' : t('inv.rien');
    majMax();
  };
  selInv.onchange = maj;
  selObj.onchange = majMax;
  maj();
  if (!await choix || !selObj.value) return;
  const n = Number(q.value), max = Number(selObj.selectedOptions[0]?.dataset.max ?? 0);
  if (!Number.isInteger(n) || n < 1 || n > max) { erreur({ code: 'montant_hors_limite' }); return; }
  try {
    etat = await avecChargeur(t('chargement'), () => appel('ajouterObjet', { inv: Number(selInv.value), h: Number(selObj.value), quantite: n }));
    rendreTout();
    toast(t('inv.ajoute'), 'ok');
  } catch (e) { erreur(e); }
}

// 7.6 ter Personnages : santé et relation, édités comme des nœuds de l'arbre.
function rendrePersonnages() {
  const p = $('#p-persos');
  const champs = etat.perso ?? [];
  const groupe = (titre, cles, icone) => {
    const l = champs.filter(c => cles.includes(c.cle));
    if (!l.length) return '';
    return `<section class="carte-perso"><header><span class="theme-icone"><svg viewBox="0 0 24 24"><path d="${icone}"/></svg></span><strong>${esc(titre)}</strong></header>
      ${l.map(c => `<div class="jauge-ligne" data-noeud="${c.id}"><label>${esc(t('perso.' + c.cle))}</label><div class="jauge"><i></i></div><span class="jauge-champ"></span></div>`).join('')}</section>`;
  };
  p.innerHTML = `<div class="tete-panneau"><span class="surtitre-panneau">${esc(t('nav.persos'))}</span><h3>${esc(t('perso.titre'))}</h3>
    <p class="aide">${esc(t('perso.texte'))}</p></div>` + (champs.length ? `<div class="persos">
    ${groupe(t('perso.joueur'), ['sante', 'santeMax'], 'M12 21s-8-5-8-11a5 5 0 019-3 5 5 0 019 3c0 6-8 11-8 11z')}
    ${groupe(t('perso.couple'), ['relation', 'relationJason', 'relationLucia', 'niveauRelation'], 'M8 11a3 3 0 100-6 3 3 0 000 6zM16 11a3 3 0 100-6 3 3 0 000 6zM2 20c0-3 3-5 6-5s6 2 6 5M12 20c0-3 2-5 4-5 3 0 6 2 6 5')}
    </div>` : `<p class="aide">${esc(t('perso.vide'))}</p>`);
  for (const c of champs) {
    const ligne = p.querySelector(`[data-noeud="${c.id}"]`);
    if (!ligne) continue;
    const jauge = ligne.querySelector('.jauge i');
    const poser = v => { jauge.style.width = `${Math.max(0, Math.min(100, (Number(v) - c.min) / (c.max - c.min) * 100))}%`; };
    poser(c.v);
    ligne.querySelector('.jauge-champ').append(editeur(c.g, c.v, c.m, async v => {
      const n = Number(v);
      if (!Number.isFinite(n) || n < c.min || n > c.max) return null;
      try { const r = await appel('noeud', { id: c.id, valeur: String(v) }); c.v = r.valeur; poser(r.valeur); majModifs(r); return r; }
      catch (e) { erreur(e); return null; }
    }));
  }
}

// 7.7 Éditeur avancé (arbre chargé à la demande)
function rendreArbre() {
  const z = $('#arbre');
  z.innerHTML = '';
  z.append(ligneNoeud({ id: etat.racine, cle: t('av.racine'), g: 'objet', n: 2 }, true));
}

function ligneNoeud(n, ouvrir) {
  const bloc = document.createElement('div');
  bloc.className = 'noeud';
  const ligne = document.createElement('div');
  ligne.className = 'noeud-ligne';
  const titre = n.nom ? `${esc(n.nom)}<i>${esc(n.cle)}</i>` : esc(n.cle);
  if (n.g === 'objet' || n.g === 'tableau') {
    const b = document.createElement('button');
    b.type = 'button';
    b.className = 'depliable';
    b.innerHTML = `<svg class="fl" viewBox="0 0 24 24"><path d="M9 6l6 6-6 6"/></svg><span class="cle">${titre}</span>
      <span class="resume">${n.g === 'objet' ? '{ }' : '[ ]'} ${esc(t('av.elements', n.n))}</span>`;
    ligne.append(b);
    bloc.append(ligne);
    const enfants = document.createElement('div');
    enfants.hidden = true;
    bloc.append(enfants);
    let charge = false;
    const basculer = async () => {
      const ouvert = !ligne.classList.contains('ouvert');
      ligne.classList.toggle('ouvert', ouvert);
      enfants.hidden = !ouvert;
      if (ouvert && !charge) { charge = true; await chargerEnfants(n.id, enfants, 0); }
    };
    b.addEventListener('click', basculer);
    if (ouvrir) basculer();
  } else {
    ligne.innerHTML = `<svg class="fl" viewBox="0 0 24 24"></svg><span class="cle">${titre}</span>`;
    if (n.g === 'nul') ligne.insertAdjacentHTML('beforeend', '<span class="resume">null</span>');
    else ligne.append(editeur(n.g, n.v, n.m, async v => {
      try { const r = await appel('noeud', { id: n.id, valeur: String(v) }); majModifs(r); return r; }
      catch (e) { erreur(e); return null; }
    }));
    bloc.append(ligne);
  }
  return bloc;
}

async function chargerEnfants(id, zone, debut) {
  try {
    const r = await appel('enfants', { id, debut });
    for (const e of r.enfants) zone.append(ligneNoeud(e));
    if (r.debut + r.enfants.length < r.total) {
      const b = document.createElement('button');
      b.className = 'btn plus';
      b.type = 'button';
      b.textContent = `${t('av.suite')} (${fmtNombre(r.total - r.debut - r.enfants.length)})`;
      b.onclick = () => { b.remove(); chargerEnfants(id, zone, r.debut + r.enfants.length); };
      zone.append(b);
    }
  } catch (e) { erreur(e); }
}

// 7.8 Modifications en attente
function rendreModifs() {
  const p = $('#p-modifs');
  const liste = etat.modifs;
  p.innerHTML = `<div class="tete-panneau"><span class="surtitre-panneau">${esc(t('nav.modifs'))}</span><h3>${esc(t('mod.titre'))}</h3></div>` +
    (etat.enAttente && !liste.length ? `<p class="aide">${esc(t('mod.structure'))}</p>` : '') +
    (liste.length ? `<div class="modifs">${liste.map((m, i) => `
      <div class="modif" style="animation-delay:${Math.min(i, 20) * 30}ms">
        <span class="chemin">${esc(m.chemin)}</span>
        <span class="avant">${esc(m.avant)}</span><span class="fleche">→</span><span class="apres">${esc(m.apres)}</span>
        <button type="button" data-id="${m.id}">${esc(t('mod.retirer'))}</button>
      </div>`).join('')}</div>` : (etat.enAttente ? '' : `<p class="aide">${esc(t('mod.aucune'))}</p>`));
  $$('#p-modifs [data-id]').forEach(b => b.addEventListener('click', async () => {
    try { etat = await appel('annulerUn', { id: Number(b.dataset.id) }); rendreTout(); }
    catch (e) { erreur(e); }
  }));
}

// 7.9 Annuler, enregistrer
$('#btn-annuler').addEventListener('click', async () => {
  if (!await confirmer(t('ann.titre'), t('ann.texte'), t('barre.annuler'), 'danger')) return;
  try { etat = await appel('annuler'); rendreTout(); } catch (e) { erreur(e); }
});
$('#btn-enregistrer').addEventListener('click', enregistrer);
document.addEventListener('keydown', e => {
  if (e.ctrlKey && e.key.toLowerCase() === 's' && ecran === 'editeur') { e.preventDefault(); if (etat?.enAttente) enregistrer(); }
});

async function enregistrer() {
  if (document.activeElement?.classList.contains('champ')) document.activeElement.blur();
  await new Promise(f => setTimeout(f, 50));   // laisse partir une saisie en cours
  if (!etat?.enAttente) return;
  if (!await confirmer(t('enr.titre'), t('enr.texte'), t('barre.enregistrer'))) return;
  try {
    const r = await avecChargeur(t('ecriture'), () => appel('enregistrer'));
    etat = r.etat;
    rendreTout();
    const voir = await modale(t('enr.ok'), `<p>${esc(t('enr.copie'))}</p><p class="chemin">${esc(r.copie)}</p>`,
      [{ txt: t('enr.voir'), val: true }, { txt: t('fermer'), cls: 'principal', val: false }]);
    if (voir) appel('dossierCopies').catch(erreur);
  } catch (e) { erreur(e); }
}

// ---------------------------------------------------------------- 8. Langue
function dessinerLangues() {
  $('#langue-nom').textContent = LANGUES[langueActuelle()];
  const menu = $('#menu-langue');
  menu.innerHTML = '';
  for (const [code, nom] of Object.entries(LANGUES)) {
    const li = document.createElement('li');
    li.innerHTML = `<button type="button" class="${code === langueActuelle() ? 'actif' : ''}"><span>${esc(nom)}</span><small>${code.toUpperCase()}</small></button>`;
    li.firstChild.onclick = () => {
      menu.hidden = true;
      appliquerLangue(code);
      appel('langue', { langue: code }).catch(() => {});
    };
    menu.append(li);
  }
}
function appliquerLangue(code) {
  choisirLangue(code);
  traduirePage();
  dessinerLangues();
  if (slots) dessinerSlots();
  if (etat) { rendrePersos(); rendreTout(); }
}
$('#btn-langue').addEventListener('click', e => { e.stopPropagation(); $('#menu-langue').hidden = !$('#menu-langue').hidden; });
document.addEventListener('click', () => { $('#menu-langue').hidden = true; });

// ---------------------------------------------------------------- 9. Lucioles
function lucioles() {
  const c = $('#lucioles'), x = c.getContext('2d');
  let w, h, pts = [];
  const taille = () => {
    w = c.width = innerWidth * devicePixelRatio; h = c.height = innerHeight * devicePixelRatio;
    pts = Array.from({ length: 60 }, () => nouvelle(true));
  };
  const nouvelle = (partout) => ({
    x: Math.random() * w, y: partout ? Math.random() * h : h + 10, r: (Math.random() * 1.8 + .6) * devicePixelRatio,
    v: (Math.random() * .35 + .12) * devicePixelRatio, o: Math.random() * Math.PI * 2, teinte: Math.random() < .5 ? '255,170,110' : '255,90,150'
  });
  addEventListener('resize', taille);
  taille();
  const tour = () => {
    x.clearRect(0, 0, w, h);
    for (const p of pts) {
      p.y -= p.v; p.o += .02; p.x += Math.sin(p.o) * .3 * devicePixelRatio;
      if (p.y < -10) Object.assign(p, nouvelle(false));
      const a = .35 + Math.sin(p.o * 1.7) * .3;
      x.beginPath(); x.arc(p.x, p.y, p.r * 3, 0, 7); x.fillStyle = `rgba(${p.teinte},${a * .15})`; x.fill();
      x.beginPath(); x.arc(p.x, p.y, p.r, 0, 7); x.fillStyle = `rgba(${p.teinte},${a})`; x.fill();
    }
    requestAnimationFrame(tour);
  };
  if (!matchMedia('(prefers-reduced-motion: reduce)').matches) tour();
}

// ---------------------------------------------------------------- 10. Démarrage
function degradeAnneaux() {
  document.body.insertAdjacentHTML('beforeend', `<svg width="0" height="0" style="position:absolute"><defs>
    <linearGradient id="degrade-anneau" x1="0" y1="0" x2="1" y2="1"><stop offset="0" stop-color="#ff3d8b"/><stop offset=".6" stop-color="#ff8a3d"/><stop offset="1" stop-color="#ffd166"/></linearGradient>
  </defs></svg>`);
}

let depart = null, demo = false;

// Mode démo : les onglets défilent seuls, chaque écran glisse doucement vers le bas.
async function demoDefiler() {
  const pause = ms => new Promise(r => setTimeout(r, ms));
  await pause(2600);
  for (const nom of ['resume', 'argent', 'activite', 'stats', 'inventaire', 'persos', 'vehicules']) {
    if (!$(`#onglets button[data-onglet="${nom}"]`)) continue;
    choisirOnglet(nom);
    await pause(1900);
    const c = $('.contenu');
    c.scrollTo({ top: Math.min(c.scrollHeight - c.clientHeight, 520), behavior: 'smooth' });
    await pause(1700);
    const q = $('#veh-q');
    if (nom === 'vehicules' && q) {
      c.scrollTo({ top: 0, behavior: 'smooth' });
      for (const lettre of 'san') { q.value += lettre; q.dispatchEvent(new Event('input')); await pause(350); }
      await pause(1800);
      q.value = ''; q.dispatchEvent(new Event('input'));
    }
  }
  choisirOnglet('resume');
}
(async function demarrer() {
  degradeAnneaux();
  lucioles();
  await Promise.all([chargerStats(), chargerPhotos()]);
  let langue = (navigator.language || 'en').slice(0, 2);
  try {
    const d = await appel('demarrer');
    depart = d.fichier;
    demo = d.demo;
    langue = d.langue || d.langueSysteme || langue;
    if (d.version) $('#version-app').textContent = 'v' + d.version;
  } catch { /* hors de l'application : langue du navigateur */ }
  choisirLangue(LANGUES[langue] ? langue : 'en');
  traduirePage();
  dessinerLangues();
  if (depart) await ouvrirAvec(() => appel('ouvrir', { chemin: depart }), 'pc');
  if (demo) demoDefiler();
})();
