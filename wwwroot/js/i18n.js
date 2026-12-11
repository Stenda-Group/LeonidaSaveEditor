// Traductions de l'interface. La langue par défaut est celle du système.
export const LANGUES = {
  fr: 'Français', en: 'English', es: 'Español', it: 'Italiano', ru: 'Русский'
};

const T = {
  fr: {
    'app.sous': 'Éditeur de sauvegardes GTA VI',
    'accueil.surtitre': 'GRAND THEFT AUTO VI',
    'accueil.titre': 'Choisis ta plateforme',
    'accueil.texte': 'Argent, statistiques, et chaque valeur de ta partie.',
    'plat.xbox': 'Xbox Series X|S', 'plat.xbox.d': 'Glisse ou importe ton fichier de sauvegarde',
    'plat.pc': 'PC', 'plat.pc.d': 'Tes parties sont trouvées automatiquement',
    'plat.ps5': 'PlayStation 5', 'plat.ps5.d': 'Prise en charge en préparation', 'plat.bientot': 'À venir',
    'retour': 'Retour', 'fermer': 'Fermer', 'annuler': 'Annuler', 'confirmer': 'Confirmer',
    'xbox.titre': 'Importe ta sauvegarde', 'xbox.texte': 'Glisse ici le fichier « 0 » d’un dossier SARC, ou choisis-le sur ton ordinateur.',
    'xbox.deposer': 'Dépose ta sauvegarde ici', 'xbox.lacher': 'Lâche pour ouvrir', 'xbox.choisir': 'Choisir un fichier',
    'xbox.aide': 'Le fichier « 0 » se trouve dans un dossier SARC0000, SARC0001… (export XBsync ou dossier de l’émulateur).',
    'pc.titre': 'Charger une partie', 'pc.recherche': 'Recherche de tes sauvegardes…', 'pc.rechercheAide': 'On parcourt tes disques, cela peut prendre quelques secondes.',
    'pc.aucune': 'Aucune sauvegarde trouvée', 'pc.aucuneAide': 'Indique le dossier du jeu ou de l’émulateur (celui qui contient « data »).',
    'pc.relancer': 'Rechercher à nouveau', 'pc.ajouter': 'Ajouter un dossier', 'pc.n': n => `${n} sauvegarde${n > 1 ? 's' : ''}`,
    'jeu.ouvert': 'Le jeu est lancé : ferme-le avant d’enregistrer, sinon il écrasera tes modifications.',
    'slot.auto': 'Sauvegarde auto', 'slot.manuelle': 'Sauvegarde', 'slot.histoire': 'Histoire', 'slot.global': 'Complétion',
    'slot.temps': 'Temps de jeu', 'slot.argent': 'Argent', 'slot.illisible': 'Sauvegarde illisible', 'slot.ouvrir': 'Modifier',
    'nav.resume': 'Résumé', 'nav.argent': 'Argent', 'nav.activite': 'Activité', 'nav.stats': 'Statistiques',
    'nav.vehicules': 'Véhicules', 'nav.avance': 'Avancé', 'nav.modifs': 'Modifications',
    'res.mission': 'Dernière mission', 'res.date': 'Enregistrée le', 'res.fichier': 'Fichier', 'res.integrite': 'Intégrité vérifiée',
    'res.montrer': 'Ouvrir le dossier', 'res.copies': 'Copies de sécurité', 'res.export': 'Exporter en JSON',
    'arg.titre': 'Argent', 'arg.texte': 'Le jeu range l’argent dans des « boîtes » de l’inventaire. Au-delà de leur capacité, l’éditeur ajoute les boîtes manquantes, comme le jeu le ferait.',
    'arg.poche': 'Liquide en poche', 'arg.courant': 'Compte courant', 'arg.epargne': 'Épargne familiale',
    'arg.max': 'Max', 'arg.limite': n => `jusqu’à ${n}`, 'arg.capacite': n => `boîtes actuelles : ${n}`,
    'arg.appliquer': 'Appliquer les montants', 'arg.applique': 'Montants appliqués : enregistre pour les écrire dans la sauvegarde.',
    'arg.indispo': 'L’argent de cette sauvegarde n’a pas une forme reconnue : il reste modifiable dans « Avancé ».',
    'act.titre': 'Activité du joueur', 'act.wanted': 'Fois recherché', 'act.deaths': 'Morts', 'act.shots': 'Coups de feu tirés', 'act.fish': 'Poissons pêchés',
    'stats.titre': 'Toutes les statistiques', 'stats.chercher': 'Rechercher une statistique…', 'stats.tous': 'Tous',
    'stats.histoire': 'Histoire', 'stats.autres': 'Autres', 'stats.plus': 'Afficher plus', 'stats.n': (n, t) => `${n} sur ${t}`,
    'stats.libelle': 'Statistique', 'stats.perso': 'Personnage', 'stats.valeur': 'Valeur',
    'veh.titre': 'Véhicules enregistrés', 'veh.modele': 'Modèle', 'veh.plaque': 'Plaque', 'veh.aucun': 'Aucun véhicule enregistré.',
    'av.titre': 'Éditeur avancé', 'av.texte': 'Toute la sauvegarde, valeur par valeur. Les noms connus remplacent les codes « $0x… ».',
    'av.racine': 'Sauvegarde', 'av.elements': n => `${n} élément${n > 1 ? 's' : ''}`, 'av.suite': 'Éléments suivants',
    'mod.titre': 'Modifications en attente', 'mod.aucune': 'Aucune modification en attente.', 'mod.avant': 'Avant', 'mod.apres': 'Après', 'mod.retirer': 'Retirer',
    'mod.structure': 'L’inventaire a été agrandi pour l’argent : ces changements partent avec l’enregistrement.',
    'barre.n': n => n === 0 ? 'Aucune modification' : `${n} modification${n > 1 ? 's' : ''} en attente`,
    'barre.structure': 'Modifications en attente',
    'barre.annuler': 'Tout annuler', 'barre.enregistrer': 'Enregistrer',
    'enr.titre': 'Enregistrer dans la sauvegarde ?',
    'enr.texte': 'Une copie de sécurité complète est faite automatiquement avant l’écriture.',
    'enr.ok': 'Sauvegarde enregistrée', 'enr.copie': 'Copie de sécurité :', 'enr.voir': 'Voir la copie',
    'ann.titre': 'Annuler toutes les modifications ?', 'ann.texte': 'Tout ce qui n’a pas été enregistré sera perdu.',
    'quitter.titre': 'Quitter sans enregistrer ?', 'quitter.texte': 'Des modifications n’ont pas été enregistrées.',
    'val.vrai': 'Oui', 'val.faux': 'Non',
    'chargement': 'Chargement…', 'ouverture': 'Ouverture de la sauvegarde…', 'ecriture': 'Écriture et vérification…',
    'err.fichier_invalide': 'Ce fichier n’est pas une sauvegarde d’histoire de GTA VI.',
    'err.fichier_illisible': 'Impossible de lire ce fichier.',
    'err.dossier_sans_sauvegarde': 'Aucune sauvegarde dans ce dossier.',
    'err.valeur_invalide': 'Valeur refusée.',
    'err.montant_hors_limite': 'Montant hors limite.',
    'err.argent_non_reconnu': 'L’argent de cette sauvegarde n’a pas une forme reconnue.',
    'err.argent_refuse': 'Montants refusés : la vérification a échoué.',
    'err.rien_a_enregistrer': 'Rien à enregistrer.',
    'err.jeu_ouvert': 'Le jeu est lancé : ferme-le avant d’enregistrer.',
    'err.ecriture_refusee': 'Écriture annulée : la sauvegarde reconstruite ne s’est pas relue à l’identique.',
    'err.ecriture_impossible': 'Impossible d’écrire la sauvegarde.',
    'err.aucune_sauvegarde': 'Aucune sauvegarde ouverte.',
    'err.erreur_inattendue': 'Erreur inattendue.',
    'err.defaut': 'Une erreur est survenue.'
  },

  en: {
    'app.sous': 'GTA VI save editor',
    'accueil.surtitre': 'GRAND THEFT AUTO VI',
    'accueil.titre': 'Choose your platform',
    'accueil.texte': 'Money, stats and every value in your playthrough.',
    'plat.xbox': 'Xbox Series X|S', 'plat.xbox.d': 'Drop or import your save file',
    'plat.pc': 'PC', 'plat.pc.d': 'Your saves are found automatically',
    'plat.ps5': 'PlayStation 5', 'plat.ps5.d': 'Support in preparation', 'plat.bientot': 'Coming soon',
    'retour': 'Back', 'fermer': 'Close', 'annuler': 'Cancel', 'confirmer': 'Confirm',
    'xbox.titre': 'Import your save', 'xbox.texte': 'Drop the “0” file from a SARC folder here, or pick it on your computer.',
    'xbox.deposer': 'Drop your save here', 'xbox.lacher': 'Release to open', 'xbox.choisir': 'Choose a file',
    'xbox.aide': 'The “0” file lives in a SARC0000, SARC0001… folder (XBsync export or emulator folder).',
    'pc.titre': 'Load a game', 'pc.recherche': 'Looking for your saves…', 'pc.rechercheAide': 'Scanning your drives, this can take a few seconds.',
    'pc.aucune': 'No save found', 'pc.aucuneAide': 'Point to the game or emulator folder (the one containing “data”).',
    'pc.relancer': 'Search again', 'pc.ajouter': 'Add a folder', 'pc.n': n => `${n} save${n > 1 ? 's' : ''}`,
    'jeu.ouvert': 'The game is running: close it before saving, or it will overwrite your changes.',
    'slot.auto': 'Autosave', 'slot.manuelle': 'Save', 'slot.histoire': 'Story', 'slot.global': 'Completion',
    'slot.temps': 'Time played', 'slot.argent': 'Money', 'slot.illisible': 'Unreadable save', 'slot.ouvrir': 'Edit',
    'nav.resume': 'Overview', 'nav.argent': 'Money', 'nav.activite': 'Activity', 'nav.stats': 'Statistics',
    'nav.vehicules': 'Vehicles', 'nav.avance': 'Advanced', 'nav.modifs': 'Changes',
    'res.mission': 'Last mission', 'res.date': 'Saved on', 'res.fichier': 'File', 'res.integrite': 'Integrity verified',
    'res.montrer': 'Open folder', 'res.copies': 'Backup copies', 'res.export': 'Export as JSON',
    'arg.titre': 'Money', 'arg.texte': 'The game keeps money in inventory “boxes”. Beyond their capacity, the editor adds the missing boxes, as the game would.',
    'arg.poche': 'Cash on hand', 'arg.courant': 'Checking account', 'arg.epargne': 'Family savings',
    'arg.max': 'Max', 'arg.limite': n => `up to ${n}`, 'arg.capacite': n => `current boxes: ${n}`,
    'arg.appliquer': 'Apply amounts', 'arg.applique': 'Amounts applied: save to write them into the file.',
    'arg.indispo': 'Money in this save has an unrecognised layout: it can still be edited under “Advanced”.',
    'act.titre': 'Player activity', 'act.wanted': 'Times wanted', 'act.deaths': 'Deaths', 'act.shots': 'Shots fired', 'act.fish': 'Fish caught',
    'stats.titre': 'All statistics', 'stats.chercher': 'Search a statistic…', 'stats.tous': 'All',
    'stats.histoire': 'Story', 'stats.autres': 'Others', 'stats.plus': 'Show more', 'stats.n': (n, t) => `${n} of ${t}`,
    'stats.libelle': 'Statistic', 'stats.perso': 'Character', 'stats.valeur': 'Value',
    'veh.titre': 'Saved vehicles', 'veh.modele': 'Model', 'veh.plaque': 'Plate', 'veh.aucun': 'No saved vehicle.',
    'av.titre': 'Advanced editor', 'av.texte': 'The whole save, value by value. Known names replace “$0x…” codes.',
    'av.racine': 'Save', 'av.elements': n => `${n} item${n > 1 ? 's' : ''}`, 'av.suite': 'Next items',
    'mod.titre': 'Pending changes', 'mod.aucune': 'No pending change.', 'mod.avant': 'Before', 'mod.apres': 'After', 'mod.retirer': 'Remove',
    'mod.structure': 'The inventory was expanded for money: these changes go out with the save.',
    'barre.n': n => n === 0 ? 'No changes' : `${n} pending change${n > 1 ? 's' : ''}`,
    'barre.structure': 'Pending changes',
    'barre.annuler': 'Discard all', 'barre.enregistrer': 'Save',
    'enr.titre': 'Write to the save?',
    'enr.texte': 'A full backup copy is made automatically before writing.',
    'enr.ok': 'Save written', 'enr.copie': 'Backup copy:', 'enr.voir': 'Show backup',
    'ann.titre': 'Discard all changes?', 'ann.texte': 'Everything not saved will be lost.',
    'quitter.titre': 'Leave without saving?', 'quitter.texte': 'Some changes have not been saved.',
    'val.vrai': 'Yes', 'val.faux': 'No',
    'chargement': 'Loading…', 'ouverture': 'Opening the save…', 'ecriture': 'Writing and verifying…',
    'err.fichier_invalide': 'This file is not a GTA VI story save.',
    'err.fichier_illisible': 'Unable to read this file.',
    'err.dossier_sans_sauvegarde': 'No save in this folder.',
    'err.valeur_invalide': 'Value rejected.',
    'err.montant_hors_limite': 'Amount out of range.',
    'err.argent_non_reconnu': 'Money in this save has an unrecognised layout.',
    'err.argent_refuse': 'Amounts rejected: verification failed.',
    'err.rien_a_enregistrer': 'Nothing to save.',
    'err.jeu_ouvert': 'The game is running: close it before saving.',
    'err.ecriture_refusee': 'Write cancelled: the rebuilt save did not read back identically.',
    'err.ecriture_impossible': 'Unable to write the save.',
    'err.aucune_sauvegarde': 'No save is open.',
    'err.erreur_inattendue': 'Unexpected error.',
    'err.defaut': 'Something went wrong.'
  },

  es: {
    'app.sous': 'Editor de partidas de GTA VI',
    'accueil.surtitre': 'GRAND THEFT AUTO VI',
    'accueil.titre': 'Elige tu plataforma',
    'accueil.texte': 'Dinero, estadísticas y cada valor de tu partida.',
    'plat.xbox': 'Xbox Series X|S', 'plat.xbox.d': 'Arrastra o importa tu archivo de guardado',
    'plat.pc': 'PC', 'plat.pc.d': 'Tus partidas se encuentran automáticamente',
    'plat.ps5': 'PlayStation 5', 'plat.ps5.d': 'Compatibilidad en preparación', 'plat.bientot': 'Próximamente',
    'retour': 'Volver', 'fermer': 'Cerrar', 'annuler': 'Cancelar', 'confirmer': 'Confirmar',
    'xbox.titre': 'Importa tu partida', 'xbox.texte': 'Arrastra aquí el archivo «0» de una carpeta SARC, o elígelo en tu ordenador.',
    'xbox.deposer': 'Suelta tu partida aquí', 'xbox.lacher': 'Suelta para abrir', 'xbox.choisir': 'Elegir un archivo',
    'xbox.aide': 'El archivo «0» está en una carpeta SARC0000, SARC0001… (exportación de XBsync o carpeta del emulador).',
    'pc.titre': 'Cargar partida', 'pc.recherche': 'Buscando tus partidas…', 'pc.rechercheAide': 'Recorriendo tus discos, puede tardar unos segundos.',
    'pc.aucune': 'No se encontró ninguna partida', 'pc.aucuneAide': 'Indica la carpeta del juego o del emulador (la que contiene «data»).',
    'pc.relancer': 'Buscar de nuevo', 'pc.ajouter': 'Añadir una carpeta', 'pc.n': n => `${n} partida${n > 1 ? 's' : ''}`,
    'jeu.ouvert': 'El juego está abierto: ciérralo antes de guardar o sobrescribirá tus cambios.',
    'slot.auto': 'Autoguardado', 'slot.manuelle': 'Guardado', 'slot.histoire': 'Historia', 'slot.global': 'Completado',
    'slot.temps': 'Tiempo jugado', 'slot.argent': 'Dinero', 'slot.illisible': 'Partida ilegible', 'slot.ouvrir': 'Editar',
    'nav.resume': 'Resumen', 'nav.argent': 'Dinero', 'nav.activite': 'Actividad', 'nav.stats': 'Estadísticas',
    'nav.vehicules': 'Vehículos', 'nav.avance': 'Avanzado', 'nav.modifs': 'Cambios',
    'res.mission': 'Última misión', 'res.date': 'Guardada el', 'res.fichier': 'Archivo', 'res.integrite': 'Integridad verificada',
    'res.montrer': 'Abrir carpeta', 'res.copies': 'Copias de seguridad', 'res.export': 'Exportar a JSON',
    'arg.titre': 'Dinero', 'arg.texte': 'El juego guarda el dinero en «cajas» del inventario. Por encima de su capacidad, el editor añade las cajas que faltan, como haría el juego.',
    'arg.poche': 'Efectivo', 'arg.courant': 'Cuenta corriente', 'arg.epargne': 'Ahorros familiares',
    'arg.max': 'Máx.', 'arg.limite': n => `hasta ${n}`, 'arg.capacite': n => `cajas actuales: ${n}`,
    'arg.appliquer': 'Aplicar importes', 'arg.applique': 'Importes aplicados: guarda para escribirlos en el archivo.',
    'arg.indispo': 'El dinero de esta partida no tiene una forma reconocida: puede editarse en «Avanzado».',
    'act.titre': 'Actividad del jugador', 'act.wanted': 'Veces buscado', 'act.deaths': 'Muertes', 'act.shots': 'Disparos', 'act.fish': 'Peces pescados',
    'stats.titre': 'Todas las estadísticas', 'stats.chercher': 'Buscar una estadística…', 'stats.tous': 'Todos',
    'stats.histoire': 'Historia', 'stats.autres': 'Otros', 'stats.plus': 'Mostrar más', 'stats.n': (n, t) => `${n} de ${t}`,
    'stats.libelle': 'Estadística', 'stats.perso': 'Personaje', 'stats.valeur': 'Valor',
    'veh.titre': 'Vehículos guardados', 'veh.modele': 'Modelo', 'veh.plaque': 'Matrícula', 'veh.aucun': 'Ningún vehículo guardado.',
    'av.titre': 'Editor avanzado', 'av.texte': 'Toda la partida, valor por valor. Los nombres conocidos sustituyen a los códigos «$0x…».',
    'av.racine': 'Partida', 'av.elements': n => `${n} elemento${n > 1 ? 's' : ''}`, 'av.suite': 'Siguientes elementos',
    'mod.titre': 'Cambios pendientes', 'mod.aucune': 'Ningún cambio pendiente.', 'mod.avant': 'Antes', 'mod.apres': 'Después', 'mod.retirer': 'Quitar',
    'mod.structure': 'El inventario se amplió para el dinero: estos cambios se escriben al guardar.',
    'barre.n': n => n === 0 ? 'Sin cambios' : `${n} cambio${n > 1 ? 's' : ''} pendiente${n > 1 ? 's' : ''}`,
    'barre.structure': 'Cambios pendientes',
    'barre.annuler': 'Descartar todo', 'barre.enregistrer': 'Guardar',
    'enr.titre': '¿Escribir en la partida?',
    'enr.texte': 'Se hace automáticamente una copia de seguridad completa antes de escribir.',
    'enr.ok': 'Partida guardada', 'enr.copie': 'Copia de seguridad:', 'enr.voir': 'Ver la copia',
    'ann.titre': '¿Descartar todos los cambios?', 'ann.texte': 'Se perderá todo lo que no se haya guardado.',
    'quitter.titre': '¿Salir sin guardar?', 'quitter.texte': 'Hay cambios sin guardar.',
    'val.vrai': 'Sí', 'val.faux': 'No',
    'chargement': 'Cargando…', 'ouverture': 'Abriendo la partida…', 'ecriture': 'Escribiendo y verificando…',
    'err.fichier_invalide': 'Este archivo no es una partida de historia de GTA VI.',
    'err.fichier_illisible': 'No se puede leer este archivo.',
    'err.dossier_sans_sauvegarde': 'No hay partidas en esta carpeta.',
    'err.valeur_invalide': 'Valor rechazado.',
    'err.montant_hors_limite': 'Importe fuera de límite.',
    'err.argent_non_reconnu': 'El dinero de esta partida no tiene una forma reconocida.',
    'err.argent_refuse': 'Importes rechazados: la verificación falló.',
    'err.rien_a_enregistrer': 'Nada que guardar.',
    'err.jeu_ouvert': 'El juego está abierto: ciérralo antes de guardar.',
    'err.ecriture_refusee': 'Escritura cancelada: la partida reconstruida no se releyó idéntica.',
    'err.ecriture_impossible': 'No se puede escribir la partida.',
    'err.aucune_sauvegarde': 'No hay ninguna partida abierta.',
    'err.erreur_inattendue': 'Error inesperado.',
    'err.defaut': 'Se ha producido un error.'
  },

  it: {
    'app.sous': 'Editor di salvataggi di GTA VI',
    'accueil.surtitre': 'GRAND THEFT AUTO VI',
    'accueil.titre': 'Scegli la tua piattaforma',
    'accueil.texte': 'Soldi, statistiche e ogni valore della tua partita.',
    'plat.xbox': 'Xbox Series X|S', 'plat.xbox.d': 'Trascina o importa il tuo file di salvataggio',
    'plat.pc': 'PC', 'plat.pc.d': 'I tuoi salvataggi vengono trovati automaticamente',
    'plat.ps5': 'PlayStation 5', 'plat.ps5.d': 'Supporto in preparazione', 'plat.bientot': 'In arrivo',
    'retour': 'Indietro', 'fermer': 'Chiudi', 'annuler': 'Annulla', 'confirmer': 'Conferma',
    'xbox.titre': 'Importa il tuo salvataggio', 'xbox.texte': 'Trascina qui il file «0» di una cartella SARC, oppure sceglilo sul computer.',
    'xbox.deposer': 'Rilascia qui il salvataggio', 'xbox.lacher': 'Rilascia per aprire', 'xbox.choisir': 'Scegli un file',
    'xbox.aide': 'Il file «0» si trova in una cartella SARC0000, SARC0001… (esportazione XBsync o cartella dell’emulatore).',
    'pc.titre': 'Carica partita', 'pc.recherche': 'Ricerca dei salvataggi…', 'pc.rechercheAide': 'Scansione dei dischi, può richiedere qualche secondo.',
    'pc.aucune': 'Nessun salvataggio trovato', 'pc.aucuneAide': 'Indica la cartella del gioco o dell’emulatore (quella che contiene «data»).',
    'pc.relancer': 'Cerca di nuovo', 'pc.ajouter': 'Aggiungi una cartella', 'pc.n': n => `${n} salvataggi${n > 1 ? '' : 'o'}`,
    'jeu.ouvert': 'Il gioco è in esecuzione: chiudilo prima di salvare, altrimenti sovrascriverà le modifiche.',
    'slot.auto': 'Salvataggio automatico', 'slot.manuelle': 'Salvataggio', 'slot.histoire': 'Storia', 'slot.global': 'Completamento',
    'slot.temps': 'Tempo di gioco', 'slot.argent': 'Soldi', 'slot.illisible': 'Salvataggio illeggibile', 'slot.ouvrir': 'Modifica',
    'nav.resume': 'Riepilogo', 'nav.argent': 'Soldi', 'nav.activite': 'Attività', 'nav.stats': 'Statistiche',
    'nav.vehicules': 'Veicoli', 'nav.avance': 'Avanzato', 'nav.modifs': 'Modifiche',
    'res.mission': 'Ultima missione', 'res.date': 'Salvato il', 'res.fichier': 'File', 'res.integrite': 'Integrità verificata',
    'res.montrer': 'Apri cartella', 'res.copies': 'Copie di sicurezza', 'res.export': 'Esporta in JSON',
    'arg.titre': 'Soldi', 'arg.texte': 'Il gioco conserva i soldi in «scatole» dell’inventario. Oltre la loro capacità, l’editor aggiunge le scatole mancanti, come farebbe il gioco.',
    'arg.poche': 'Contanti', 'arg.courant': 'Conto corrente', 'arg.epargne': 'Risparmi di famiglia',
    'arg.max': 'Max', 'arg.limite': n => `fino a ${n}`, 'arg.capacite': n => `scatole attuali: ${n}`,
    'arg.appliquer': 'Applica gli importi', 'arg.applique': 'Importi applicati: salva per scriverli nel file.',
    'arg.indispo': 'I soldi di questo salvataggio hanno una forma non riconosciuta: si possono modificare in «Avanzato».',
    'act.titre': 'Attività del giocatore', 'act.wanted': 'Volte ricercato', 'act.deaths': 'Morti', 'act.shots': 'Colpi sparati', 'act.fish': 'Pesci pescati',
    'stats.titre': 'Tutte le statistiche', 'stats.chercher': 'Cerca una statistica…', 'stats.tous': 'Tutti',
    'stats.histoire': 'Storia', 'stats.autres': 'Altri', 'stats.plus': 'Mostra altro', 'stats.n': (n, t) => `${n} di ${t}`,
    'stats.libelle': 'Statistica', 'stats.perso': 'Personaggio', 'stats.valeur': 'Valore',
    'veh.titre': 'Veicoli salvati', 'veh.modele': 'Modello', 'veh.plaque': 'Targa', 'veh.aucun': 'Nessun veicolo salvato.',
    'av.titre': 'Editor avanzato', 'av.texte': 'Tutto il salvataggio, valore per valore. I nomi noti sostituiscono i codici «$0x…».',
    'av.racine': 'Salvataggio', 'av.elements': n => `${n} element${n > 1 ? 'i' : 'o'}`, 'av.suite': 'Elementi successivi',
    'mod.titre': 'Modifiche in sospeso', 'mod.aucune': 'Nessuna modifica in sospeso.', 'mod.avant': 'Prima', 'mod.apres': 'Dopo', 'mod.retirer': 'Rimuovi',
    'mod.structure': 'L’inventario è stato ampliato per i soldi: queste modifiche vengono scritte al salvataggio.',
    'barre.n': n => n === 0 ? 'Nessuna modifica' : `${n} modific${n > 1 ? 'he' : 'a'} in sospeso`,
    'barre.structure': 'Modifiche in sospeso',
    'barre.annuler': 'Annulla tutto', 'barre.enregistrer': 'Salva',
    'enr.titre': 'Scrivere nel salvataggio?',
    'enr.texte': 'Prima della scrittura viene fatta automaticamente una copia di sicurezza completa.',
    'enr.ok': 'Salvataggio scritto', 'enr.copie': 'Copia di sicurezza:', 'enr.voir': 'Mostra la copia',
    'ann.titre': 'Annullare tutte le modifiche?', 'ann.texte': 'Tutto ciò che non è stato salvato andrà perso.',
    'quitter.titre': 'Uscire senza salvare?', 'quitter.texte': 'Alcune modifiche non sono state salvate.',
    'val.vrai': 'Sì', 'val.faux': 'No',
    'chargement': 'Caricamento…', 'ouverture': 'Apertura del salvataggio…', 'ecriture': 'Scrittura e verifica…',
    'err.fichier_invalide': 'Questo file non è un salvataggio della storia di GTA VI.',
    'err.fichier_illisible': 'Impossibile leggere questo file.',
    'err.dossier_sans_sauvegarde': 'Nessun salvataggio in questa cartella.',
    'err.valeur_invalide': 'Valore rifiutato.',
    'err.montant_hors_limite': 'Importo fuori limite.',
    'err.argent_non_reconnu': 'I soldi di questo salvataggio hanno una forma non riconosciuta.',
    'err.argent_refuse': 'Importi rifiutati: verifica non riuscita.',
    'err.rien_a_enregistrer': 'Niente da salvare.',
    'err.jeu_ouvert': 'Il gioco è in esecuzione: chiudilo prima di salvare.',
    'err.ecriture_refusee': 'Scrittura annullata: il salvataggio ricostruito non è stato riletto identico.',
    'err.ecriture_impossible': 'Impossibile scrivere il salvataggio.',
    'err.aucune_sauvegarde': 'Nessun salvataggio aperto.',
    'err.erreur_inattendue': 'Errore imprevisto.',
    'err.defaut': 'Si è verificato un errore.'
  },

  ru: {
    'app.sous': 'Редактор сохранений GTA VI',
    'accueil.surtitre': 'GRAND THEFT AUTO VI',
    'accueil.titre': 'Выберите платформу',
    'accueil.texte': 'Деньги, статистика и любое значение вашего прохождения.',
    'plat.xbox': 'Xbox Series X|S', 'plat.xbox.d': 'Перетащите или импортируйте файл сохранения',
    'plat.pc': 'ПК', 'plat.pc.d': 'Сохранения находятся автоматически',
    'plat.ps5': 'PlayStation 5', 'plat.ps5.d': 'Поддержка в разработке', 'plat.bientot': 'Скоро',
    'retour': 'Назад', 'fermer': 'Закрыть', 'annuler': 'Отмена', 'confirmer': 'Подтвердить',
    'xbox.titre': 'Импорт сохранения', 'xbox.texte': 'Перетащите сюда файл «0» из папки SARC или выберите его на компьютере.',
    'xbox.deposer': 'Перетащите сохранение сюда', 'xbox.lacher': 'Отпустите, чтобы открыть', 'xbox.choisir': 'Выбрать файл',
    'xbox.aide': 'Файл «0» находится в папке SARC0000, SARC0001… (экспорт XBsync или папка эмулятора).',
    'pc.titre': 'Загрузить игру', 'pc.recherche': 'Поиск сохранений…', 'pc.rechercheAide': 'Сканируем диски, это может занять несколько секунд.',
    'pc.aucune': 'Сохранения не найдены', 'pc.aucuneAide': 'Укажите папку игры или эмулятора (ту, где есть «data»).',
    'pc.relancer': 'Искать снова', 'pc.ajouter': 'Добавить папку', 'pc.n': n => `Сохранений: ${n}`,
    'jeu.ouvert': 'Игра запущена: закройте её перед записью, иначе она перезапишет изменения.',
    'slot.auto': 'Автосохранение', 'slot.manuelle': 'Сохранение', 'slot.histoire': 'Сюжет', 'slot.global': 'Прогресс',
    'slot.temps': 'Время в игре', 'slot.argent': 'Деньги', 'slot.illisible': 'Сохранение не читается', 'slot.ouvrir': 'Изменить',
    'nav.resume': 'Обзор', 'nav.argent': 'Деньги', 'nav.activite': 'Активность', 'nav.stats': 'Статистика',
    'nav.vehicules': 'Транспорт', 'nav.avance': 'Расширенный', 'nav.modifs': 'Изменения',
    'res.mission': 'Последняя миссия', 'res.date': 'Сохранено', 'res.fichier': 'Файл', 'res.integrite': 'Целостность проверена',
    'res.montrer': 'Открыть папку', 'res.copies': 'Резервные копии', 'res.export': 'Экспорт в JSON',
    'arg.titre': 'Деньги', 'arg.texte': 'Игра хранит деньги в «ящиках» инвентаря. Сверх их вместимости редактор добавляет недостающие ящики, как это сделала бы игра.',
    'arg.poche': 'Наличные', 'arg.courant': 'Текущий счёт', 'arg.epargne': 'Семейные сбережения',
    'arg.max': 'Макс.', 'arg.limite': n => `до ${n}`, 'arg.capacite': n => `текущие ящики: ${n}`,
    'arg.appliquer': 'Применить суммы', 'arg.applique': 'Суммы применены: сохраните, чтобы записать их в файл.',
    'arg.indispo': 'Деньги в этом сохранении имеют неизвестную структуру: их можно изменить в разделе «Расширенный».',
    'act.titre': 'Активность игрока', 'act.wanted': 'Раз в розыске', 'act.deaths': 'Смерти', 'act.shots': 'Выстрелы', 'act.fish': 'Поймано рыбы',
    'stats.titre': 'Вся статистика', 'stats.chercher': 'Найти показатель…', 'stats.tous': 'Все',
    'stats.histoire': 'Сюжет', 'stats.autres': 'Другие', 'stats.plus': 'Показать ещё', 'stats.n': (n, t) => `${n} из ${t}`,
    'stats.libelle': 'Показатель', 'stats.perso': 'Персонаж', 'stats.valeur': 'Значение',
    'veh.titre': 'Сохранённый транспорт', 'veh.modele': 'Модель', 'veh.plaque': 'Номер', 'veh.aucun': 'Нет сохранённого транспорта.',
    'av.titre': 'Расширенный редактор', 'av.texte': 'Всё сохранение, значение за значением. Известные имена заменяют коды «$0x…».',
    'av.racine': 'Сохранение', 'av.elements': n => `элементов: ${n}`, 'av.suite': 'Следующие элементы',
    'mod.titre': 'Ожидающие изменения', 'mod.aucune': 'Нет ожидающих изменений.', 'mod.avant': 'До', 'mod.apres': 'После', 'mod.retirer': 'Убрать',
    'mod.structure': 'Инвентарь расширен для денег: эти изменения будут записаны при сохранении.',
    'barre.n': n => n === 0 ? 'Нет изменений' : `Ожидающих изменений: ${n}`,
    'barre.structure': 'Есть изменения',
    'barre.annuler': 'Отменить всё', 'barre.enregistrer': 'Сохранить',
    'enr.titre': 'Записать в сохранение?',
    'enr.texte': 'Перед записью автоматически создаётся полная резервная копия.',
    'enr.ok': 'Сохранение записано', 'enr.copie': 'Резервная копия:', 'enr.voir': 'Показать копию',
    'ann.titre': 'Отменить все изменения?', 'ann.texte': 'Всё несохранённое будет потеряно.',
    'quitter.titre': 'Выйти без сохранения?', 'quitter.texte': 'Есть несохранённые изменения.',
    'val.vrai': 'Да', 'val.faux': 'Нет',
    'chargement': 'Загрузка…', 'ouverture': 'Открытие сохранения…', 'ecriture': 'Запись и проверка…',
    'err.fichier_invalide': 'Этот файл не является сюжетным сохранением GTA VI.',
    'err.fichier_illisible': 'Не удалось прочитать файл.',
    'err.dossier_sans_sauvegarde': 'В этой папке нет сохранений.',
    'err.valeur_invalide': 'Значение отклонено.',
    'err.montant_hors_limite': 'Сумма вне допустимого диапазона.',
    'err.argent_non_reconnu': 'Деньги в этом сохранении имеют неизвестную структуру.',
    'err.argent_refuse': 'Суммы отклонены: проверка не пройдена.',
    'err.rien_a_enregistrer': 'Нечего сохранять.',
    'err.jeu_ouvert': 'Игра запущена: закройте её перед записью.',
    'err.ecriture_refusee': 'Запись отменена: пересобранное сохранение не совпало при проверке.',
    'err.ecriture_impossible': 'Не удалось записать сохранение.',
    'err.aucune_sauvegarde': 'Нет открытого сохранения.',
    'err.erreur_inattendue': 'Непредвиденная ошибка.',
    'err.defaut': 'Произошла ошибка.'
  }
};

// Écrans ajoutés : activité par thème, inventaire, personnages, plaques.
const PLUS = {
  fr: {
    'accueil.texte': 'Argent, inventaire, plaques, relations, statistiques et chaque valeur de ta partie.',
    'nav.inventaire': 'Inventaire', 'nav.persos': 'Personnages',
    'act.texte': 'Les statistiques que le jeu affiche dans son menu, rangées par thème. Chaque valeur se modifie.',
    'act.enbref': 'En bref', 'act.n': n => `${n} statistique${n > 1 ? 's' : ''}`, 'act.vide': 'Aucune statistique ne correspond.',
    'act.cat.progression': 'Progression', 'act.cat.recherche': 'Police et recherche', 'act.cat.braquages': 'Braquages',
    'act.cat.argent': 'Argent et dépenses', 'act.cat.combat': 'Combat', 'act.cat.morts': 'Morts',
    'act.cat.deplacements': 'Véhicules et déplacements', 'act.cat.nature': 'Pêche et chasse',
    'act.cat.forme': 'Forme et consommation', 'act.cat.loisirs': 'Loisirs et collections', 'act.cat.autres': 'Divers',
    'stats.duo': 'À deux',
    'stats.ecran': 'Menu du jeu',
    'inv.titre': 'Inventaire', 'inv.texte': 'Armes et leurs pièces, munitions, boissons, nourriture et objets de poche. Tenues et propriétés restent dans « Avancé ».',
    'inv.inv': n => `Inventaire ${n}`, 'inv.f.munitions': 'Munitions', 'inv.f.boissons': 'Boissons', 'inv.f.nourriture': 'Nourriture', 'inv.f.poche': 'Objets de poche',
    'inv.ajouter': 'Ajouter un objet', 'inv.ajout.titre': 'Ajouter un objet', 'inv.objet': 'Objet', 'inv.quantite': 'Quantité', 'inv.dans': 'Inventaire',
    'inv.ajoute': 'Objet ajouté : enregistre pour l’écrire dans la sauvegarde.', 'inv.vide': 'Aucun objet modifiable dans cette sauvegarde.',
    'inv.max': n => `max ${n}`, 'inv.rien': 'Tous les objets connus sont déjà dans cet inventaire.',
    'perso.titre': 'Personnages', 'perso.texte': 'Santé du personnage joué et relation entre Jason et Lucia, telles que le jeu les enregistre.',
    'perso.joueur': 'Personnage joué', 'perso.couple': 'Jason et Lucia',
    'perso.sante': 'Santé', 'perso.santeMax': 'Santé maximale', 'perso.relation': 'Relation',
    'perso.relationJason': 'Relation (côté Jason)', 'perso.relationLucia': 'Relation (côté Lucia)', 'perso.niveauRelation': 'Niveau de relation',
    'perso.vide': 'Ces valeurs sont absentes de cette sauvegarde.',
    'veh.texte': 'Les véhicules que le jeu garde en mémoire. La plaque se change, et les pièces des modèles connus aussi (bêta) ; le modèle, lui, reste le même.',
    'veh.perso': 'Véhicule personnel', 'veh.suivi': 'Véhicule laissé en ville', 'veh.photos': 'Voir des photos',
    'veh.plaque.aide': '8 caractères au plus : lettres, chiffres, espaces.', 'veh.plaque.ok': 'Plaque changée : enregistre pour l’écrire.',
    'veh.sansPlaque': 'Sans plaque lisible',
    'err.objet_deja_present': 'Cet objet est déjà dans l’inventaire : modifie sa quantité.',
    'err.objet_sans_modele': 'Cet inventaire ne contient aucun objet de cette famille : l’emplacement de rangement est inconnu.',
    'err.objet_refuse': 'Objet refusé.', 'err.objet_verification': 'Ajout annulé : la vérification a échoué.',
    'err.plaque_invalide': 'Plaque invalide : 8 caractères au plus, lettres, chiffres ou espaces.'
  },
  en: {
    'accueil.texte': 'Money, inventory, plates, relationships, statistics and every value in your playthrough.',
    'nav.inventaire': 'Inventory', 'nav.persos': 'Characters',
    'act.texte': 'The statistics the game shows in its menu, grouped by theme. Every value can be edited.',
    'act.enbref': 'At a glance', 'act.n': n => `${n} statistic${n > 1 ? 's' : ''}`, 'act.vide': 'No statistic matches.',
    'act.cat.progression': 'Progress', 'act.cat.recherche': 'Police & wanted level', 'act.cat.braquages': 'Robberies',
    'act.cat.argent': 'Money & spending', 'act.cat.combat': 'Combat', 'act.cat.morts': 'Deaths',
    'act.cat.deplacements': 'Vehicles & travel', 'act.cat.nature': 'Fishing & hunting',
    'act.cat.forme': 'Fitness & consumption', 'act.cat.loisirs': 'Leisure & collections', 'act.cat.autres': 'Miscellaneous',
    'stats.duo': 'Together',
    'stats.ecran': 'Game menu',
    'inv.titre': 'Inventory', 'inv.texte': 'Weapons and their parts, ammo, drinks, food and pocket items. Outfits and properties stay under “Advanced”.',
    'inv.inv': n => `Inventory ${n}`, 'inv.f.munitions': 'Ammo', 'inv.f.boissons': 'Drinks', 'inv.f.nourriture': 'Food', 'inv.f.poche': 'Pocket items',
    'inv.ajouter': 'Add an item', 'inv.ajout.titre': 'Add an item', 'inv.objet': 'Item', 'inv.quantite': 'Quantity', 'inv.dans': 'Inventory',
    'inv.ajoute': 'Item added: save to write it into the file.', 'inv.vide': 'No editable item in this save.',
    'inv.max': n => `max ${n}`, 'inv.rien': 'Every known item is already in this inventory.',
    'perso.titre': 'Characters', 'perso.texte': 'Health of the played character and the relationship between Jason and Lucia, as the game stores them.',
    'perso.joueur': 'Played character', 'perso.couple': 'Jason & Lucia',
    'perso.sante': 'Health', 'perso.santeMax': 'Maximum health', 'perso.relation': 'Relationship',
    'perso.relationJason': 'Relationship (Jason’s side)', 'perso.relationLucia': 'Relationship (Lucia’s side)', 'perso.niveauRelation': 'Relationship level',
    'perso.vide': 'These values are missing from this save.',
    'veh.texte': 'The vehicles the game keeps in memory. The plate can be changed, and so can the parts of known models (beta); the model itself stays the same.',
    'veh.perso': 'Personal vehicle', 'veh.suivi': 'Vehicle left in town', 'veh.photos': 'See photos',
    'veh.plaque.aide': 'Up to 8 characters: letters, digits, spaces.', 'veh.plaque.ok': 'Plate changed: save to write it.',
    'veh.sansPlaque': 'No readable plate',
    'err.objet_deja_present': 'This item is already in the inventory: edit its quantity.',
    'err.objet_sans_modele': 'This inventory holds no item of this kind: its storage slot is unknown.',
    'err.objet_refuse': 'Item rejected.', 'err.objet_verification': 'Item not added: verification failed.',
    'err.plaque_invalide': 'Invalid plate: up to 8 letters, digits or spaces.'
  },
  es: {
    'accueil.texte': 'Dinero, inventario, matrículas, relaciones, estadísticas y cada valor de tu partida.',
    'nav.inventaire': 'Inventario', 'nav.persos': 'Personajes',
    'act.texte': 'Las estadísticas que el juego muestra en su menú, agrupadas por tema. Cada valor se puede modificar.',
    'act.enbref': 'De un vistazo', 'act.n': n => `${n} estadística${n > 1 ? 's' : ''}`, 'act.vide': 'Ninguna estadística coincide.',
    'act.cat.progression': 'Progreso', 'act.cat.recherche': 'Policía y búsqueda', 'act.cat.braquages': 'Robos',
    'act.cat.argent': 'Dinero y gastos', 'act.cat.combat': 'Combate', 'act.cat.morts': 'Muertes',
    'act.cat.deplacements': 'Vehículos y desplazamientos', 'act.cat.nature': 'Pesca y caza',
    'act.cat.forme': 'Forma física y consumo', 'act.cat.loisirs': 'Ocio y colecciones', 'act.cat.autres': 'Varios',
    'stats.duo': 'Juntos',
    'stats.ecran': 'Menú del juego',
    'inv.titre': 'Inventario', 'inv.texte': 'Armas y sus piezas, munición, bebidas, comida y objetos de bolsillo. Atuendos y propiedades siguen en «Avanzado».',
    'inv.inv': n => `Inventario ${n}`, 'inv.f.munitions': 'Munición', 'inv.f.boissons': 'Bebidas', 'inv.f.nourriture': 'Comida', 'inv.f.poche': 'Objetos de bolsillo',
    'inv.ajouter': 'Añadir un objeto', 'inv.ajout.titre': 'Añadir un objeto', 'inv.objet': 'Objeto', 'inv.quantite': 'Cantidad', 'inv.dans': 'Inventario',
    'inv.ajoute': 'Objeto añadido: guarda para escribirlo en el archivo.', 'inv.vide': 'Ningún objeto editable en esta partida.',
    'inv.max': n => `máx. ${n}`, 'inv.rien': 'Todos los objetos conocidos ya están en este inventario.',
    'perso.titre': 'Personajes', 'perso.texte': 'Salud del personaje jugado y relación entre Jason y Lucia, tal como las guarda el juego.',
    'perso.joueur': 'Personaje jugado', 'perso.couple': 'Jason y Lucia',
    'perso.sante': 'Salud', 'perso.santeMax': 'Salud máxima', 'perso.relation': 'Relación',
    'perso.relationJason': 'Relación (lado de Jason)', 'perso.relationLucia': 'Relación (lado de Lucia)', 'perso.niveauRelation': 'Nivel de relación',
    'perso.vide': 'Estos valores no están en esta partida.',
    'veh.texte': 'Los vehículos que el juego guarda en memoria. La matrícula se puede cambiar, y también las piezas de los modelos conocidos (beta); el modelo no cambia.',
    'veh.perso': 'Vehículo personal', 'veh.suivi': 'Vehículo dejado en la ciudad', 'veh.photos': 'Ver fotos',
    'veh.plaque.aide': 'Hasta 8 caracteres: letras, cifras, espacios.', 'veh.plaque.ok': 'Matrícula cambiada: guarda para escribirla.',
    'veh.sansPlaque': 'Sin matrícula legible',
    'err.objet_deja_present': 'Este objeto ya está en el inventario: modifica su cantidad.',
    'err.objet_sans_modele': 'Este inventario no tiene ningún objeto de este tipo: se desconoce su lugar de almacenamiento.',
    'err.objet_refuse': 'Objeto rechazado.', 'err.objet_verification': 'Objeto no añadido: la verificación falló.',
    'err.plaque_invalide': 'Matrícula no válida: hasta 8 letras, cifras o espacios.'
  },
  it: {
    'accueil.texte': 'Soldi, inventario, targhe, relazioni, statistiche e ogni valore della tua partita.',
    'nav.inventaire': 'Inventario', 'nav.persos': 'Personaggi',
    'act.texte': 'Le statistiche che il gioco mostra nel suo menu, raggruppate per tema. Ogni valore è modificabile.',
    'act.enbref': 'In breve', 'act.n': n => `${n} statistic${n > 1 ? 'he' : 'a'}`, 'act.vide': 'Nessuna statistica corrisponde.',
    'act.cat.progression': 'Progressi', 'act.cat.recherche': 'Polizia e ricercato', 'act.cat.braquages': 'Rapine',
    'act.cat.argent': 'Soldi e spese', 'act.cat.combat': 'Combattimento', 'act.cat.morts': 'Morti',
    'act.cat.deplacements': 'Veicoli e spostamenti', 'act.cat.nature': 'Pesca e caccia',
    'act.cat.forme': 'Forma fisica e consumi', 'act.cat.loisirs': 'Svago e collezioni', 'act.cat.autres': 'Varie',
    'stats.duo': 'Insieme',
    'stats.ecran': 'Menu del gioco',
    'inv.titre': 'Inventario', 'inv.texte': 'Armi e i loro pezzi, munizioni, bevande, cibo e oggetti tascabili. Abiti e proprietà restano in «Avanzato».',
    'inv.inv': n => `Inventario ${n}`, 'inv.f.munitions': 'Munizioni', 'inv.f.boissons': 'Bevande', 'inv.f.nourriture': 'Cibo', 'inv.f.poche': 'Oggetti tascabili',
    'inv.ajouter': 'Aggiungi un oggetto', 'inv.ajout.titre': 'Aggiungi un oggetto', 'inv.objet': 'Oggetto', 'inv.quantite': 'Quantità', 'inv.dans': 'Inventario',
    'inv.ajoute': 'Oggetto aggiunto: salva per scriverlo nel file.', 'inv.vide': 'Nessun oggetto modificabile in questo salvataggio.',
    'inv.max': n => `max ${n}`, 'inv.rien': 'Tutti gli oggetti conosciuti sono già in questo inventario.',
    'perso.titre': 'Personaggi', 'perso.texte': 'Salute del personaggio giocato e relazione tra Jason e Lucia, così come il gioco le salva.',
    'perso.joueur': 'Personaggio giocato', 'perso.couple': 'Jason e Lucia',
    'perso.sante': 'Salute', 'perso.santeMax': 'Salute massima', 'perso.relation': 'Relazione',
    'perso.relationJason': 'Relazione (lato Jason)', 'perso.relationLucia': 'Relazione (lato Lucia)', 'perso.niveauRelation': 'Livello di relazione',
    'perso.vide': 'Questi valori mancano in questo salvataggio.',
    'veh.texte': 'I veicoli che il gioco tiene in memoria. La targa si può cambiare, e anche i pezzi dei modelli noti (beta); il modello resta lo stesso.',
    'veh.perso': 'Veicolo personale', 'veh.suivi': 'Veicolo lasciato in città', 'veh.photos': 'Vedi foto',
    'veh.plaque.aide': 'Massimo 8 caratteri: lettere, cifre, spazi.', 'veh.plaque.ok': 'Targa cambiata: salva per scriverla.',
    'veh.sansPlaque': 'Nessuna targa leggibile',
    'err.objet_deja_present': 'Questo oggetto è già nell’inventario: modifica la sua quantità.',
    'err.objet_sans_modele': 'Questo inventario non contiene oggetti di questo tipo: il posto in cui riporlo è sconosciuto.',
    'err.objet_refuse': 'Oggetto rifiutato.', 'err.objet_verification': 'Oggetto non aggiunto: verifica non riuscita.',
    'err.plaque_invalide': 'Targa non valida: massimo 8 lettere, cifre o spazi.'
  },
  ru: {
    'accueil.texte': 'Деньги, инвентарь, номера, отношения, статистика и любое значение вашей игры.',
    'nav.inventaire': 'Инвентарь', 'nav.persos': 'Персонажи',
    'act.texte': 'Статистика, которую игра показывает в своём меню, по темам. Любое значение можно изменить.',
    'act.enbref': 'Кратко', 'act.n': n => `Статистик: ${n}`, 'act.vide': 'Ничего не найдено.',
    'act.cat.progression': 'Прогресс', 'act.cat.recherche': 'Полиция и розыск', 'act.cat.braquages': 'Ограбления',
    'act.cat.argent': 'Деньги и расходы', 'act.cat.combat': 'Бой', 'act.cat.morts': 'Смерти',
    'act.cat.deplacements': 'Транспорт и перемещения', 'act.cat.nature': 'Рыбалка и охота',
    'act.cat.forme': 'Форма и потребление', 'act.cat.loisirs': 'Досуг и коллекции', 'act.cat.autres': 'Разное',
    'stats.duo': 'Вместе',
    'stats.ecran': 'Меню игры',
    'inv.titre': 'Инвентарь', 'inv.texte': 'Оружие и его детали, патроны, напитки, еда и карманные предметы. Одежда и недвижимость — в разделе «Расширенный».',
    'inv.inv': n => `Инвентарь ${n}`, 'inv.f.munitions': 'Патроны', 'inv.f.boissons': 'Напитки', 'inv.f.nourriture': 'Еда', 'inv.f.poche': 'Карманные предметы',
    'inv.ajouter': 'Добавить предмет', 'inv.ajout.titre': 'Добавить предмет', 'inv.objet': 'Предмет', 'inv.quantite': 'Количество', 'inv.dans': 'Инвентарь',
    'inv.ajoute': 'Предмет добавлен: сохраните, чтобы записать его в файл.', 'inv.vide': 'В этом сохранении нет изменяемых предметов.',
    'inv.max': n => `макс. ${n}`, 'inv.rien': 'Все известные предметы уже есть в этом инвентаре.',
    'perso.titre': 'Персонажи', 'perso.texte': 'Здоровье текущего персонажа и отношения Джейсона и Лусии — так, как их хранит игра.',
    'perso.joueur': 'Текущий персонаж', 'perso.couple': 'Джейсон и Лусия',
    'perso.sante': 'Здоровье', 'perso.santeMax': 'Максимум здоровья', 'perso.relation': 'Отношения',
    'perso.relationJason': 'Отношения (со стороны Джейсона)', 'perso.relationLucia': 'Отношения (со стороны Лусии)', 'perso.niveauRelation': 'Уровень отношений',
    'perso.vide': 'Этих значений нет в сохранении.',
    'veh.texte': 'Машины, которые игра хранит в памяти. Можно сменить номер и детали известных моделей (бета); сама модель не меняется.',
    'veh.perso': 'Личная машина', 'veh.suivi': 'Машина, оставленная в городе', 'veh.photos': 'Смотреть фото',
    'veh.plaque.aide': 'До 8 символов: буквы, цифры, пробелы.', 'veh.plaque.ok': 'Номер изменён: сохраните, чтобы записать.',
    'veh.sansPlaque': 'Номер не читается',
    'err.objet_deja_present': 'Этот предмет уже есть в инвентаре: измените его количество.',
    'err.objet_sans_modele': 'В этом инвентаре нет предметов такого типа: место хранения неизвестно.',
    'err.objet_refuse': 'Предмет отклонён.', 'err.objet_verification': 'Предмет не добавлен: проверка не пройдена.',
    'err.plaque_invalide': 'Неверный номер: до 8 латинских букв, цифр или пробелов.'
  }
};
for (const [l, cles] of Object.entries(PLUS)) Object.assign(T[l], cles);
// Résumé refait (lecture seule).
const RESUME = {
  fr: {
    'res.lecture': 'Lecture seule', 'res.jason': 'Jason', 'res.lucia': 'Lucia', 'res.total': 'Fortune totale',
    'res.distance': 'Distance parcourue', 'res.elim': 'Ennemis éliminés', 'res.morts': 'Morts', 'res.recherche': 'Fois recherché',
    'res.gagne': 'Total gagné', 'res.vols': 'Véhicules volés', 'res.sec.faits': 'Faits marquants par thème',
    'res.sec.favoris': 'Préférés du joueur', 'res.sec.persos': 'Jason et Lucia', 'res.sec.garage': 'Garage',
    'res.sec.inv': 'Inventaire', 'res.sec.fichier': 'Fiche technique', 'res.aucun': 'Rien à afficher.',
    'res.f.taille': 'Taille du fichier', 'res.f.jsav': 'Données décompressées', 'res.f.blocs': 'Blocs de données',
    'res.f.format': 'Format', 'res.f.version': 'Version du conteneur', 'res.f.copies': 'Copies de sécurité', 'res.f.plateforme': 'Plateforme',
    'res.f.chemin': 'Emplacement', 'res.objets': n => `${n} objets`, 'res.vehicules': n => `${n} véhicules`,
    'res.part': 'part du temps de jeu', 'res.km': 'km'
  },
  en: {
    'res.lecture': 'Read only', 'res.jason': 'Jason', 'res.lucia': 'Lucia', 'res.total': 'Total wealth',
    'res.distance': 'Distance traveled', 'res.elim': 'Enemies killed', 'res.morts': 'Deaths', 'res.recherche': 'Times wanted',
    'res.gagne': 'Total earned', 'res.vols': 'Vehicles stolen', 'res.sec.faits': 'Highlights by theme',
    'res.sec.favoris': 'Player favorites', 'res.sec.persos': 'Jason and Lucia', 'res.sec.garage': 'Garage',
    'res.sec.inv': 'Inventory', 'res.sec.fichier': 'Technical sheet', 'res.aucun': 'Nothing to show.',
    'res.f.taille': 'File size', 'res.f.jsav': 'Decompressed data', 'res.f.blocs': 'Data blocks',
    'res.f.format': 'Format', 'res.f.version': 'Container version', 'res.f.copies': 'Backup copies', 'res.f.plateforme': 'Platform',
    'res.f.chemin': 'Location', 'res.objets': n => `${n} items`, 'res.vehicules': n => `${n} vehicles`,
    'res.part': 'share of play time', 'res.km': 'km'
  },
  es: {
    'res.lecture': 'Solo lectura', 'res.jason': 'Jason', 'res.lucia': 'Lucia', 'res.total': 'Fortuna total',
    'res.distance': 'Distancia recorrida', 'res.elim': 'Enemigos eliminados', 'res.morts': 'Muertes', 'res.recherche': 'Veces buscado',
    'res.gagne': 'Total ganado', 'res.vols': 'Vehículos robados', 'res.sec.faits': 'Lo más destacado por tema',
    'res.sec.favoris': 'Favoritos del jugador', 'res.sec.persos': 'Jason y Lucia', 'res.sec.garage': 'Garaje',
    'res.sec.inv': 'Inventario', 'res.sec.fichier': 'Ficha técnica', 'res.aucun': 'Nada que mostrar.',
    'res.f.taille': 'Tamaño del archivo', 'res.f.jsav': 'Datos descomprimidos', 'res.f.blocs': 'Bloques de datos',
    'res.f.format': 'Formato', 'res.f.version': 'Versión del contenedor', 'res.f.copies': 'Copias de seguridad', 'res.f.plateforme': 'Plataforma',
    'res.f.chemin': 'Ubicación', 'res.objets': n => `${n} objetos`, 'res.vehicules': n => `${n} vehículos`,
    'res.part': 'del tiempo de juego', 'res.km': 'km'
  },
  it: {
    'res.lecture': 'Sola lettura', 'res.jason': 'Jason', 'res.lucia': 'Lucia', 'res.total': 'Patrimonio totale',
    'res.distance': 'Distanza percorsa', 'res.elim': 'Nemici uccisi', 'res.morts': 'Morti', 'res.recherche': 'Volte ricercato',
    'res.gagne': 'Totale guadagnato', 'res.vols': 'Veicoli rubati', 'res.sec.faits': 'Momenti salienti per tema',
    'res.sec.favoris': 'Preferiti del giocatore', 'res.sec.persos': 'Jason e Lucia', 'res.sec.garage': 'Garage',
    'res.sec.inv': 'Inventario', 'res.sec.fichier': 'Scheda tecnica', 'res.aucun': 'Niente da mostrare.',
    'res.f.taille': 'Dimensione del file', 'res.f.jsav': 'Dati decompressi', 'res.f.blocs': 'Blocchi di dati',
    'res.f.format': 'Formato', 'res.f.version': 'Versione del contenitore', 'res.f.copies': 'Copie di sicurezza', 'res.f.plateforme': 'Piattaforma',
    'res.f.chemin': 'Posizione', 'res.objets': n => `${n} oggetti`, 'res.vehicules': n => `${n} veicoli`,
    'res.part': 'del tempo di gioco', 'res.km': 'km'
  },
  ru: {
    'res.lecture': 'Только просмотр', 'res.jason': 'Джейсон', 'res.lucia': 'Лусия', 'res.total': 'Общее состояние',
    'res.distance': 'Пройдено', 'res.elim': 'Убито врагов', 'res.morts': 'Смерти', 'res.recherche': 'Раз в розыске',
    'res.gagne': 'Всего заработано', 'res.vols': 'Угнано машин', 'res.sec.faits': 'Главное по темам',
    'res.sec.favoris': 'Любимое у игрока', 'res.sec.persos': 'Джейсон и Лусия', 'res.sec.garage': 'Гараж',
    'res.sec.inv': 'Инвентарь', 'res.sec.fichier': 'Технические данные', 'res.aucun': 'Нечего показать.',
    'res.f.taille': 'Размер файла', 'res.f.jsav': 'Распакованные данные', 'res.f.blocs': 'Блоки данных',
    'res.f.format': 'Формат', 'res.f.version': 'Версия контейнера', 'res.f.copies': 'Резервные копии', 'res.f.plateforme': 'Платформа',
    'res.f.chemin': 'Расположение', 'res.objets': n => `предметов: ${n}`, 'res.vehicules': n => `машин: ${n}`,
    'res.part': 'от времени в игре', 'res.km': 'км'
  }
};
for (const [l, cles] of Object.entries(RESUME)) Object.assign(T[l], cles);

// Armes de l'inventaire : pièces, familles, don d'une arme (bêta).
const ARMES = {
  fr: {
    'arm.titre': 'Armes', 'arm.donner': 'Donner une arme', 'arm.beta': 'Bêta', 'arm.donner.titre': 'Donner une arme (bêta)',
    'arm.donner.texte': "L'arme est ajoutée avec ses pièces d'origine. Essaie-la en jeu avant de jouer longtemps sur cette sauvegarde : la copie de secours permet de revenir en arrière.",
    'arm.arme': 'Arme', 'arm.donnee': 'Arme ajoutée', 'arm.rien': 'Toutes les armes connues sont déjà dans cet inventaire.',
    'arm.pieces': n => `${n} pièce${n > 1 ? 's' : ''}`, 'arm.sans': 'Aucune pièce modifiable', 'arm.chargement': 'Pièces…', 'arm.change': 'Pièce changée',
    'arm.fam.pistol': 'Pistolets', 'arm.fam.revolver': 'Revolvers', 'arm.fam.smg': 'Pistolets-mitrailleurs', 'arm.fam.autorifle': "Fusils d'assaut",
    'arm.fam.shotgun': 'Fusils à pompe et de chasse', 'arm.fam.sniper': 'Fusils de précision', 'arm.fam.tacrifle': 'Carabines', 'arm.fam.heavy': 'Mitrailleuses',
    'arm.fam.melee': 'Armes blanches', 'arm.fam.sports': 'Loisirs', 'arm.fam.tool': 'Outils',
    'arm.p.barrel': 'Canon', 'arm.p.frame': 'Carcasse', 'arm.p.mag': 'Chargeur', 'arm.p.magazine': 'Chargeur', 'arm.p.pgrip': 'Poignée', 'arm.p.sight': 'Organes de visée',
    'arm.p.slide': 'Culasse', 'arm.p.trigger': 'Détente', 'arm.p.muzzle': 'Bouche du canon', 'arm.p.bolt': 'Verrou', 'arm.p.follower': 'Élévateur', 'arm.p.forend': 'Devant',
    'arm.p.rcvr': 'Boîtier', 'arm.p.stock': 'Crosse', 'arm.p.hguard': 'Garde-main', 'arm.p.optic': 'Optique', 'arm.p.decoration': 'Décoration', 'arm.p.magassist': 'Aide au chargement',
    'arm.p.accessory': 'Accessoire', 'arm.p.accs': 'Accessoire', 'arm.p.dcover': 'Couvre-culasse', 'arm.p.?': 'Pièce inconnue'
  },
  en: {
    'arm.titre': 'Weapons', 'arm.donner': 'Give a weapon', 'arm.beta': 'Beta', 'arm.donner.titre': 'Give a weapon (beta)',
    'arm.donner.texte': 'The weapon is added with its stock parts. Try it in game before playing long on this save: the backup copy lets you roll back.',
    'arm.arme': 'Weapon', 'arm.donnee': 'Weapon added', 'arm.rien': 'Every known weapon is already in this inventory.',
    'arm.pieces': n => `${n} part${n > 1 ? 's' : ''}`, 'arm.sans': 'No editable part', 'arm.chargement': 'Parts…', 'arm.change': 'Part changed',
    'arm.fam.pistol': 'Pistols', 'arm.fam.revolver': 'Revolvers', 'arm.fam.smg': 'Submachine guns', 'arm.fam.autorifle': 'Assault rifles',
    'arm.fam.shotgun': 'Shotguns', 'arm.fam.sniper': 'Sniper rifles', 'arm.fam.tacrifle': 'Carbines', 'arm.fam.heavy': 'Machine guns',
    'arm.fam.melee': 'Melee', 'arm.fam.sports': 'Leisure', 'arm.fam.tool': 'Tools',
    'arm.p.barrel': 'Barrel', 'arm.p.frame': 'Frame', 'arm.p.mag': 'Magazine', 'arm.p.magazine': 'Magazine', 'arm.p.pgrip': 'Grip', 'arm.p.sight': 'Sights',
    'arm.p.slide': 'Slide', 'arm.p.trigger': 'Trigger', 'arm.p.muzzle': 'Muzzle', 'arm.p.bolt': 'Bolt', 'arm.p.follower': 'Follower', 'arm.p.forend': 'Forend',
    'arm.p.rcvr': 'Receiver', 'arm.p.stock': 'Stock', 'arm.p.hguard': 'Handguard', 'arm.p.optic': 'Optic', 'arm.p.decoration': 'Decoration', 'arm.p.magassist': 'Mag assist',
    'arm.p.accessory': 'Accessory', 'arm.p.accs': 'Accessory', 'arm.p.dcover': 'Dust cover', 'arm.p.?': 'Unknown part'
  },
  es: {
    'arm.titre': 'Armas', 'arm.donner': 'Dar un arma', 'arm.beta': 'Beta', 'arm.donner.titre': 'Dar un arma (beta)',
    'arm.donner.texte': 'El arma se añade con sus piezas de serie. Pruébala en el juego antes de jugar mucho con esta partida: la copia de seguridad permite volver atrás.',
    'arm.arme': 'Arma', 'arm.donnee': 'Arma añadida', 'arm.rien': 'Todas las armas conocidas ya están en este inventario.',
    'arm.pieces': n => `${n} pieza${n > 1 ? 's' : ''}`, 'arm.sans': 'Ninguna pieza editable', 'arm.chargement': 'Piezas…', 'arm.change': 'Pieza cambiada',
    'arm.fam.pistol': 'Pistolas', 'arm.fam.revolver': 'Revólveres', 'arm.fam.smg': 'Subfusiles', 'arm.fam.autorifle': 'Fusiles de asalto',
    'arm.fam.shotgun': 'Escopetas', 'arm.fam.sniper': 'Fusiles de precisión', 'arm.fam.tacrifle': 'Carabinas', 'arm.fam.heavy': 'Ametralladoras',
    'arm.fam.melee': 'Cuerpo a cuerpo', 'arm.fam.sports': 'Ocio', 'arm.fam.tool': 'Herramientas',
    'arm.p.barrel': 'Cañón', 'arm.p.frame': 'Armazón', 'arm.p.mag': 'Cargador', 'arm.p.magazine': 'Cargador', 'arm.p.pgrip': 'Empuñadura', 'arm.p.sight': 'Miras',
    'arm.p.slide': 'Corredera', 'arm.p.trigger': 'Gatillo', 'arm.p.muzzle': 'Boca', 'arm.p.bolt': 'Cerrojo', 'arm.p.follower': 'Elevador', 'arm.p.forend': 'Guardamanos',
    'arm.p.rcvr': 'Cajón de mecanismos', 'arm.p.stock': 'Culata', 'arm.p.hguard': 'Guardamanos', 'arm.p.optic': 'Óptica', 'arm.p.decoration': 'Decoración', 'arm.p.magassist': 'Ayuda de carga',
    'arm.p.accessory': 'Accesorio', 'arm.p.accs': 'Accesorio', 'arm.p.dcover': 'Tapa antipolvo', 'arm.p.?': 'Pieza desconocida'
  },
  it: {
    'arm.titre': 'Armi', 'arm.donner': "Dai un'arma", 'arm.beta': 'Beta', 'arm.donner.titre': "Dai un'arma (beta)",
    'arm.donner.texte': "L'arma viene aggiunta con i pezzi di serie. Provala in gioco prima di giocare a lungo su questo salvataggio: la copia di sicurezza permette di tornare indietro.",
    'arm.arme': 'Arma', 'arm.donnee': 'Arma aggiunta', 'arm.rien': 'Tutte le armi conosciute sono già in questo inventario.',
    'arm.pieces': n => `${n} ${n > 1 ? 'pezzi' : 'pezzo'}`, 'arm.sans': 'Nessun pezzo modificabile', 'arm.chargement': 'Pezzi…', 'arm.change': 'Pezzo cambiato',
    'arm.fam.pistol': 'Pistole', 'arm.fam.revolver': 'Revolver', 'arm.fam.smg': 'Mitragliette', 'arm.fam.autorifle': "Fucili d'assalto",
    'arm.fam.shotgun': 'Fucili a pompa', 'arm.fam.sniper': 'Fucili di precisione', 'arm.fam.tacrifle': 'Carabine', 'arm.fam.heavy': 'Mitragliatrici',
    'arm.fam.melee': 'Armi bianche', 'arm.fam.sports': 'Svago', 'arm.fam.tool': 'Attrezzi',
    'arm.p.barrel': 'Canna', 'arm.p.frame': 'Fusto', 'arm.p.mag': 'Caricatore', 'arm.p.magazine': 'Caricatore', 'arm.p.pgrip': 'Impugnatura', 'arm.p.sight': 'Mire',
    'arm.p.slide': 'Carrello', 'arm.p.trigger': 'Grilletto', 'arm.p.muzzle': 'Volata', 'arm.p.bolt': 'Otturatore', 'arm.p.follower': 'Elevatore', 'arm.p.forend': 'Astina',
    'arm.p.rcvr': 'Castello', 'arm.p.stock': 'Calcio', 'arm.p.hguard': 'Paramano', 'arm.p.optic': 'Ottica', 'arm.p.decoration': 'Decorazione', 'arm.p.magassist': 'Aiuto caricatore',
    'arm.p.accessory': 'Accessorio', 'arm.p.accs': 'Accessorio', 'arm.p.dcover': 'Copriotturatore', 'arm.p.?': 'Pezzo sconosciuto'
  },
  ru: {
    'arm.titre': 'Оружие', 'arm.donner': 'Выдать оружие', 'arm.beta': 'Бета', 'arm.donner.titre': 'Выдать оружие (бета)',
    'arm.donner.texte': 'Оружие добавляется со штатными деталями. Проверьте его в игре, прежде чем долго играть на этом сохранении: резервная копия позволит откатиться.',
    'arm.arme': 'Оружие', 'arm.donnee': 'Оружие добавлено', 'arm.rien': 'Всё известное оружие уже есть в этом инвентаре.',
    'arm.pieces': n => `Деталей: ${n}`, 'arm.sans': 'Нет изменяемых деталей', 'arm.chargement': 'Детали…', 'arm.change': 'Деталь заменена',
    'arm.fam.pistol': 'Пистолеты', 'arm.fam.revolver': 'Револьверы', 'arm.fam.smg': 'Пистолеты-пулемёты', 'arm.fam.autorifle': 'Автоматы',
    'arm.fam.shotgun': 'Дробовики', 'arm.fam.sniper': 'Снайперские винтовки', 'arm.fam.tacrifle': 'Карабины', 'arm.fam.heavy': 'Пулемёты',
    'arm.fam.melee': 'Холодное оружие', 'arm.fam.sports': 'Досуг', 'arm.fam.tool': 'Инструменты',
    'arm.p.barrel': 'Ствол', 'arm.p.frame': 'Рамка', 'arm.p.mag': 'Магазин', 'arm.p.magazine': 'Магазин', 'arm.p.pgrip': 'Рукоять', 'arm.p.sight': 'Прицельные приспособления',
    'arm.p.slide': 'Затвор-кожух', 'arm.p.trigger': 'Спуск', 'arm.p.muzzle': 'Дульное устройство', 'arm.p.bolt': 'Затвор', 'arm.p.follower': 'Подаватель', 'arm.p.forend': 'Цевьё',
    'arm.p.rcvr': 'Ствольная коробка', 'arm.p.stock': 'Приклад', 'arm.p.hguard': 'Цевьё', 'arm.p.optic': 'Оптика', 'arm.p.decoration': 'Украшение', 'arm.p.magassist': 'Ускоритель заряжания',
    'arm.p.accessory': 'Аксессуар', 'arm.p.accs': 'Аксессуар', 'arm.p.dcover': 'Пылезащитная крышка', 'arm.p.?': 'Неизвестная деталь'
  }
};
for (const [l, cles] of Object.entries(ARMES)) Object.assign(T[l], cles);

// Pièces des véhicules (bêta).
const GARAGE = {
  fr: { 'gar.pieces': 'Pièces', 'gar.fermer': 'Fermer', 'gar.aucune': '— Aucune —', 'gar.rien': 'Aucune pièce connue pour ce modèle.',
    'gar.texte': "Fonction bêta : seules les pièces dont le jeu donne le nom sont proposées. Essaie le véhicule en jeu après l'enregistrement ; la copie de secours permet de revenir en arrière.",
    'gar.p.rims': 'Jantes', 'gar.p.brakediscs': 'Disques de frein', 'gar.p.bonnet': 'Capot', 'gar.p.bonnet_catches': 'Attaches de capot', 'gar.p.bumper_f': 'Pare-chocs avant',
    'gar.p.bumper_r': 'Pare-chocs arrière', 'gar.p.exhaust': 'Échappement', 'gar.p.intakes': "Prises d'air", 'gar.p.roof_attachments': 'Galerie de toit', 'gar.p.splitter': 'Lame avant',
    'gar.p.spoiler': 'Aileron', 'gar.p.truckbed_accessories': 'Benne', 'gar.p.seats': 'Sièges', 'gar.p.steering': 'Volant', 'gar.p.boost': 'Nitro',
    'gar.p.wear_engine': 'Usure du moteur', 'gar.p.wear_bodywork': 'Usure de la carrosserie', 'gar.p.wear_exhaust': "Usure de l'échappement", 'gar.p.wear_interior': "Usure de l'habitacle",
    'gar.p.wear_tires': 'Usure des pneus', 'gar.p.wear_wheels': 'Usure des roues', 'gar.p.kits': 'Kit', 'gar.p.manufacturer_paint': "Peinture d'origine", 'gar.p.manufacturer_paint_type': 'Type de peinture' },
  en: { 'gar.pieces': 'Parts', 'gar.fermer': 'Close', 'gar.aucune': '— None —', 'gar.rien': 'No known part for this model.',
    'gar.texte': 'Beta feature: only parts the game names are offered. Try the vehicle in game after saving; the backup copy lets you roll back.',
    'gar.p.rims': 'Rims', 'gar.p.brakediscs': 'Brake discs', 'gar.p.bonnet': 'Hood', 'gar.p.bonnet_catches': 'Hood catches', 'gar.p.bumper_f': 'Front bumper',
    'gar.p.bumper_r': 'Rear bumper', 'gar.p.exhaust': 'Exhaust', 'gar.p.intakes': 'Intakes', 'gar.p.roof_attachments': 'Roof rack', 'gar.p.splitter': 'Splitter',
    'gar.p.spoiler': 'Spoiler', 'gar.p.truckbed_accessories': 'Truck bed', 'gar.p.seats': 'Seats', 'gar.p.steering': 'Steering wheel', 'gar.p.boost': 'Nitrous',
    'gar.p.wear_engine': 'Engine wear', 'gar.p.wear_bodywork': 'Bodywork wear', 'gar.p.wear_exhaust': 'Exhaust wear', 'gar.p.wear_interior': 'Interior wear',
    'gar.p.wear_tires': 'Tire wear', 'gar.p.wear_wheels': 'Wheel wear', 'gar.p.kits': 'Kit', 'gar.p.manufacturer_paint': 'Factory paint', 'gar.p.manufacturer_paint_type': 'Paint type' },
  es: { 'gar.pieces': 'Piezas', 'gar.fermer': 'Cerrar', 'gar.aucune': '— Ninguna —', 'gar.rien': 'Ninguna pieza conocida para este modelo.',
    'gar.texte': 'Función beta: solo se ofrecen las piezas cuyo nombre da el juego. Prueba el vehículo en el juego tras guardar; la copia de seguridad permite volver atrás.',
    'gar.p.rims': 'Llantas', 'gar.p.brakediscs': 'Discos de freno', 'gar.p.bonnet': 'Capó', 'gar.p.bonnet_catches': 'Cierres del capó', 'gar.p.bumper_f': 'Parachoques delantero',
    'gar.p.bumper_r': 'Parachoques trasero', 'gar.p.exhaust': 'Escape', 'gar.p.intakes': 'Tomas de aire', 'gar.p.roof_attachments': 'Baca', 'gar.p.splitter': 'Alerón delantero',
    'gar.p.spoiler': 'Alerón', 'gar.p.truckbed_accessories': 'Caja', 'gar.p.seats': 'Asientos', 'gar.p.steering': 'Volante', 'gar.p.boost': 'Nitro',
    'gar.p.wear_engine': 'Desgaste del motor', 'gar.p.wear_bodywork': 'Desgaste de carrocería', 'gar.p.wear_exhaust': 'Desgaste del escape', 'gar.p.wear_interior': 'Desgaste del interior',
    'gar.p.wear_tires': 'Desgaste de neumáticos', 'gar.p.wear_wheels': 'Desgaste de ruedas', 'gar.p.kits': 'Kit', 'gar.p.manufacturer_paint': 'Pintura de fábrica', 'gar.p.manufacturer_paint_type': 'Tipo de pintura' },
  it: { 'gar.pieces': 'Pezzi', 'gar.fermer': 'Chiudi', 'gar.aucune': '— Nessuno —', 'gar.rien': 'Nessun pezzo noto per questo modello.',
    'gar.texte': 'Funzione beta: sono proposti solo i pezzi di cui il gioco dà il nome. Prova il veicolo in gioco dopo il salvataggio; la copia di sicurezza permette di tornare indietro.',
    'gar.p.rims': 'Cerchi', 'gar.p.brakediscs': 'Dischi freno', 'gar.p.bonnet': 'Cofano', 'gar.p.bonnet_catches': 'Ganci del cofano', 'gar.p.bumper_f': 'Paraurti anteriore',
    'gar.p.bumper_r': 'Paraurti posteriore', 'gar.p.exhaust': 'Scarico', 'gar.p.intakes': "Prese d'aria", 'gar.p.roof_attachments': 'Portapacchi', 'gar.p.splitter': 'Splitter',
    'gar.p.spoiler': 'Spoiler', 'gar.p.truckbed_accessories': 'Cassone', 'gar.p.seats': 'Sedili', 'gar.p.steering': 'Volante', 'gar.p.boost': 'Nitro',
    'gar.p.wear_engine': 'Usura del motore', 'gar.p.wear_bodywork': 'Usura della carrozzeria', 'gar.p.wear_exhaust': 'Usura dello scarico', 'gar.p.wear_interior': "Usura dell'abitacolo",
    'gar.p.wear_tires': 'Usura degli pneumatici', 'gar.p.wear_wheels': 'Usura delle ruote', 'gar.p.kits': 'Kit', 'gar.p.manufacturer_paint': 'Vernice di fabbrica', 'gar.p.manufacturer_paint_type': 'Tipo di vernice' },
  ru: { 'gar.pieces': 'Детали', 'gar.fermer': 'Закрыть', 'gar.aucune': '— Нет —', 'gar.rien': 'Для этой модели нет известных деталей.',
    'gar.texte': 'Бета-функция: предлагаются только детали, названия которых есть в игре. Проверьте машину в игре после сохранения; резервная копия позволит откатиться.',
    'gar.p.rims': 'Диски', 'gar.p.brakediscs': 'Тормозные диски', 'gar.p.bonnet': 'Капот', 'gar.p.bonnet_catches': 'Замки капота', 'gar.p.bumper_f': 'Передний бампер',
    'gar.p.bumper_r': 'Задний бампер', 'gar.p.exhaust': 'Выхлоп', 'gar.p.intakes': 'Воздухозаборники', 'gar.p.roof_attachments': 'Багажник на крыше', 'gar.p.splitter': 'Сплиттер',
    'gar.p.spoiler': 'Спойлер', 'gar.p.truckbed_accessories': 'Кузов', 'gar.p.seats': 'Сиденья', 'gar.p.steering': 'Руль', 'gar.p.boost': 'Закись азота',
    'gar.p.wear_engine': 'Износ двигателя', 'gar.p.wear_bodywork': 'Износ кузова', 'gar.p.wear_exhaust': 'Износ выхлопа', 'gar.p.wear_interior': 'Износ салона',
    'gar.p.wear_tires': 'Износ шин', 'gar.p.wear_wheels': 'Износ колёс', 'gar.p.kits': 'Комплект', 'gar.p.manufacturer_paint': 'Заводская краска', 'gar.p.manufacturer_paint_type': 'Тип краски' }
};
for (const [l, cles] of Object.entries(GARAGE)) Object.assign(T[l], cles);


// Objets génériques du jeu (les marques restent telles quelles).
const OBJETS = {
  'RPG Ammo': ['Roquettes RPG', 'Cohetes RPG', 'Razzi RPG', 'Ракеты РПГ'],
  'Speargun Ammo': ['Harpons', 'Arpones', 'Arpioni', 'Гарпуны'],
  'Tactical Rifle Ammo': ['Munitions de fusil tactique', 'Munición de fusil táctico', 'Munizioni per fucile tattico', 'Патроны для тактической винтовки'],
  'Machine Gun Ammo': ['Munitions de mitrailleuse', 'Munición de ametralladora', 'Munizioni per mitragliatrice', 'Патроны для пулемёта'],
  'Pistol Ammo': ['Munitions de pistolet', 'Munición de pistola', 'Munizioni per pistola', 'Патроны для пистолета'],
  'Revolver Ammo': ['Munitions de revolver', 'Munición de revólver', 'Munizioni per revolver', 'Патроны для револьвера'],
  'Assault Rifle Ammo': ['Munitions de fusil d’assaut', 'Munición de fusil de asalto', 'Munizioni per fucile d’assalto', 'Патроны для штурмовой винтовки'],
  'Shotgun Ammo': ['Cartouches de fusil à pompe', 'Cartuchos de escopeta', 'Cartucce per fucile a pompa', 'Патроны для дробовика'],
  'SMG Ammo': ['Munitions de pistolet-mitrailleur', 'Munición de subfusil', 'Munizioni per mitraglietta', 'Патроны для пистолета-пулемёта'],
  'Sniper Rifle Ammo': ['Munitions de fusil de précision', 'Munición de fusil de francotirador', 'Munizioni per fucile di precisione', 'Патроны для снайперской винтовки'],
  'Small Game Rifle Ammo': ['Munitions de carabine de chasse', 'Munición de rifle de caza menor', 'Munizioni per carabina da caccia', 'Патроны для охотничьей винтовки'],
  'Sticky Bomb': ['Bombe collante', 'Bomba adhesiva', 'Bomba adesiva', 'Липкая бомба'],
  'Frag Grenade': ['Grenade à fragmentation', 'Granada de fragmentación', 'Granata a frammentazione', 'Осколочная граната'],
  'Protein Shake': ['Shake protéiné', 'Batido de proteínas', 'Frullato proteico', 'Протеиновый коктейль'],
  'Coffee': ['Café', 'Café', 'Caffè', 'Кофе'],
  'Apple': ['Pomme', 'Manzana', 'Mela', 'Яблоко'],
  'Mac and Cheese': ['Macaronis au fromage', 'Macarrones con queso', 'Maccheroni al formaggio', 'Макароны с сыром'],
  'Sandwich': ['Sandwich', 'Sándwich', 'Panino', 'Сэндвич'],
  'Muesli': ['Muesli', 'Muesli', 'Muesli', 'Мюсли'],
  'Adrenaline': ['Adrénaline', 'Adrenalina', 'Adrenalina', 'Адреналин'],
  'Cigarettes': ['Cigarettes', 'Cigarrillos', 'Sigarette', 'Сигареты'],
  'Joint': ['Joint', 'Porro', 'Spinello', 'Косяк'],
  'CBD Soda': ['Soda au CBD', 'Refresco de CBD', 'Bibita al CBD', 'Газировка с КБД']
};
const RANG = { fr: 0, es: 1, it: 2, ru: 3 };
export function nomObjet(l) { return RANG[langue] != null && OBJETS[l] ? OBJETS[l][RANG[langue]] : l; }

// Libellés des statistiques du menu du jeu (data/stats.tsv : clé, en, fr, es, it, ru).
// Les autres statistiques sont « base · sujet » : data/names.tsv traduit les bases (« b:kills »)
// et les sujets (« s:benchpress », « s:canada goose »…). Un « # » tient la place d'un numéro.
const STATS = new Map();
const NOMS = new Map();
const COLONNE = { en: 1, fr: 2, es: 3, it: 4, ru: 5 };
async function lireTable(fichier, f) {
  try {
    const txt = await (await fetch(fichier)).text();
    for (const l of txt.split(/\r?\n/)) { const c = l.split('\t'); if (c.length === 6) f(c); }
  } catch { /* sans table : les libellés restent en anglais */ }
}
export async function chargerStats() {
  await Promise.all([
    lireTable('data/stats.tsv', c => STATS.set(c[0], c)),
    lireTable('data/names.tsv', c => NOMS.set(c[0].toLowerCase(), c))
  ]);
}
/** Libellé du jeu sans son suffixe de personnage (« … (Jason) »). */
export const cleStat = l => l.replace(/\s*\((Jason|Lucia)\)$/, '');
const humain = s => {
  const x = s.replace(/_/g, ' ').replace(/\s+/g, ' ').trim().toLowerCase();
  return x.charAt(0).toUpperCase() + x.slice(1);
};
function traduit(prefixe, x) {
  const c = NOMS.get(prefixe + x.toLowerCase());
  if (c) return c[COLONNE[langue]];
  const m = /^(.*?)(\d+)$/.exec(x);
  const d = m && NOMS.get(prefixe + m[1].toLowerCase() + '#');
  return d ? d[COLONNE[langue]].replace('#', m[2]) : null;
}
/** Sujet d'une statistique ou d'un préféré : nom du jeu traduit quand on le connaît. */
export function nomSujet(x) {
  if (!x) return '';
  const v = traduit('s:', x);
  if (v) return v;
  if (/^[0-9a-f]{8}$/.test(x)) return '#' + x;
  // Un nom du jeu (avec majuscules) se garde tel quel ; un nom interne se rend lisible.
  return /[A-Z]/.test(x) ? x : humain(x);
}
export function nomStat(l) {
  const c = STATS.get(cleStat(l));
  if (c) return c[COLONNE[langue]];
  const i = l.indexOf(' · ');
  if (i < 0) return humain(l);
  const b = l.slice(0, i), q = l.slice(i + 3);
  const base = traduit('b:', b) ?? (/^[0-9a-f]{8}$/.test(b) ? '#' + b : humain(b));
  return `${base} · ${nomSujet(q)}`;
}

let langue = 'en';
export function choisirLangue(l) { langue = T[l] ? l : 'en'; document.documentElement.lang = langue; }
export function langueActuelle() { return langue; }
export function t(cle, ...args) {
  const v = T[langue][cle] ?? T.en[cle] ?? cle;
  return typeof v === 'function' ? v(...args) : v;
}
/** Remplit tous les [data-t] (texte) et [data-t-ph] (indication de saisie). */
export function traduirePage(racine = document) {
  racine.querySelectorAll('[data-t]').forEach(e => { e.textContent = t(e.dataset.t); });
  racine.querySelectorAll('[data-t-ph]').forEach(e => { e.placeholder = t(e.dataset.tPh); });
  racine.querySelectorAll('[data-t-title]').forEach(e => { e.title = t(e.dataset.tTitle); });
}
