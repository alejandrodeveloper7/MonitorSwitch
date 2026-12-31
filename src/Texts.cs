using System.Collections.Generic;

// Every text of the interface, in English and Spanish at the same time. The diagnostics are always in English.
public static class T
{
    public static readonly Dictionary<string, string> Languages = new Dictionary<string, string> { { "en", "English" }, { "es", "Español" } };
    public static readonly Dictionary<string, string[]> All = new Dictionary<string, string[]>();

    // The text in the language of the person. An unknown key is shown as it is.
    public static string Get(string key, params object[] args) { return In(Settings.Current.Lang, key, args); }

    public static string In(string lang, string key, params object[] args)
    {
        string[] both;
        if (!All.TryGetValue(key, out both)) return key;
        return args.Length == 0 ? both[lang == "es" ? 1 : 0] : string.Format(both[lang == "es" ? 1 : 0], args);
    }

    static void Add(string key, string en, string es) { All.Add(key, new[] { en, es }); }

    static T()
    {
        // Main window
        Add("pick", "Pick a mode", "Elige un modo");
        Add("edit", "Edit", "Editar");
        Add("minimize", "Minimize", "Minimizar");
        Add("noModes", "No modes yet. Press Edit to make one.", "No hay modos. Pulsa Editar para crear uno.");
        Add("detecting", "Looking for monitors...", "Detectando monitores...");
        Add("now", "Right now:", "Ahora mismo:");
        Add("isMain", "main", "principal");
        Add("applied", "Mode {0} applied.", "Modo {0} aplicado.");
        Add("undoing", "Undoing the change...", "Deshaciendo el cambio...");
        Add("undone", "Change undone. Everything is as it was.", "Cambio deshecho. Todo está como antes.");
        Add("startFailed", "Something failed at the start:", "Error al arrancar:");
        Add("savedIn", "(saved in {0})", "(guardado en {0})");

        // Applying a mode
        Add("applying", "Applying {0}...", "Aplicando {0}...");
        Add("turningOn", "Turning on the disabled monitors...", "Activando los monitores desactivados...");
        Add("noMain", "The mode \"{0}\" has no main monitor. Choose one in the editor.", "El modo \"{0}\" no tiene monitor principal. Ponle uno en el editor.");
        Add("notFound", "{0} was not found. Is it on and connected?", "No encuentro {0}. ¿Está encendido y conectado?");
        Add("notSupported", "{0} does not support {1}×{2} at {3} Hz.", "{0} no admite {1}×{2} a {3} Hz.");
        Add("rejected", "Windows did not accept the change in {0} (code {1}).", "Windows ha rechazado el cambio en {0} (código {1}).");

        // Keep the change?
        Add("keepIt", "Keep this setup?", "¿Mantener esta configuración?");
        Add("undoIn", "Without an answer, it is undone in {0} s.", "Si no contestas, se deshace en {0} s.");
        Add("dontAsk", "Don't ask again", "No volver a preguntar");
        Add("keep", "Keep", "Mantener");
        Add("undo", "Undo", "Deshacer");

        // Editor
        Add("editModes", "Edit modes", "Editar modos");
        Add("add", "+ Add", "+ Añadir");
        Add("delete", "Delete", "Borrar");
        Add("up", "▲ Up", "▲ Subir");
        Add("down", "▼ Down", "▼ Bajar");
        Add("copyNow", "Copy what I have now", "Copiar lo que tengo ahora");
        Add("name", "Name", "Nombre");
        Add("color", "Color", "Color");
        Add("monitor", "Monitor", "Monitor");
        Add("position", "Position", "Posición");
        Add("resolution", "Resolution", "Resolución");
        Add("pos.Main", "Main", "Principal");
        Add("pos.Left", "Left", "Izquierda");
        Add("pos.Right", "Right", "Derecha");
        Add("pos.Above", "Above", "Arriba");
        Add("pos.Below", "Below", "Abajo");
        Add("pos.Off", "Off", "Apagado");
        Add("isOff", "(off)", "(apagado)");
        Add("highest", "The highest", "La máxima");
        Add("rowsHelp", "Monitors other than the main one are centered on the side you choose.\nIf a mode uses a disabled monitor, the app turns it back on.",
            "Los monitores que no sean el principal se colocan centrados en el lado que elijas.\nSi un modo usa un monitor desactivado, la app lo vuelve a activar.");
        Add("noModeYet", "There are no modes yet.\nAdd one, or copy what you have now.", "Todavía no hay modos.\nAñade uno o copia lo que tienes ahora.");
        Add("noMonitors", "No monitors were found.", "No se ha detectado ningún monitor.");
        Add("diagnostics", "Copy diagnostics", "Copiar diagnóstico");
        Add("diagnosticsTip", "Everything Windows says about your monitors, as text to paste in a bug report", "Todo lo que Windows dice de tus monitores, en texto, para pegarlo al avisar de un error");
        Add("diagnosticsDone", "Copied. It has the models and identifiers of your monitors: paste it only where you want to share them.", "Copiado. Lleva los modelos y los identificadores de tus monitores: pégalo solo donde quieras compartirlos.");
        Add("save", "Save", "Guardar");
        Add("cancel", "Cancel", "Cancelar");
        Add("mode", "Mode", "Modo");
        Add("newMode", "New mode", "Modo nuevo");
        Add("currentMode", "Current setup", "Modo actual");
        Add("current", "Current", "Actual");
        Add("mainOnly", "Main only", "Solo principal");
        Add("unnamed", "(no name)", "(sin nombre)");
        Add("deleteIt", "Delete the mode \"{0}\"?", "¿Borrar el modo \"{0}\"?");
        Add("needsName", "There is a mode without a name.", "Hay un modo sin nombre.");
        Add("needsMain", "The mode \"{0}\" needs one main monitor.", "El modo \"{0}\" necesita un monitor como Principal.");

        // Files and failures
        Add("cannotRead", "The modes could not be read:\n{0}\n\nThe app starts with new ones. A copy of the old file is kept as {1}.", "No se han podido leer los modos:\n{0}\n\nLa app empieza con unos nuevos. Se guarda una copia del archivo viejo como {1}.");
        Add("notModes", "{0} has no modes of MonitorSwitch.", "{0} no tiene modos de MonitorSwitch.");
        Add("cannotSave", "The file could not be saved: {0}\n{1}", "No se ha podido guardar {0}:\n{1}");
        Add("failed", "The app has failed:\n\n{0}\n\nDetails in {1}", "La app ha fallado:\n\n{0}\n\nDetalles en {1}");

        // Settings of this app
        Add("askToKeep", "Ask before keeping a change of mode", "Pedir confirmación al cambiar de modo");
        Add("askToKeepHint", "Without an answer in 15 seconds, everything goes back to how it was.", "Si no contestas en 15 segundos, todo vuelve a como estaba.");

        // Common base: same texts as the sibling apps
        Add("base.settings", "Settings", "Ajustes");
        Add("base.language", "Language", "Idioma");
        Add("base.back", "Background color", "Color de fondo");
        Add("base.color", "Accent color", "Color de detalle");
        Add("base.colorHint", "The colors of your modes do not change.", "Los colores de tus modos no cambian.");
        Add("base.default", "Original", "Original");
        Add("base.custom", "Another color", "Otro color");
        Add("base.updates", "Tell me when there is a new version", "Avisarme cuando haya una versión nueva");
        Add("base.updatesHint", "Asks GitHub once a day at most. It sends nothing about you or your monitors.", "Pregunta a GitHub una vez al día como mucho. No envía nada sobre ti ni sobre tus monitores.");
        Add("base.check", "Check now", "Comprobar ahora");
        Add("base.checking", "Checking…", "Comprobando…");
        Add("base.upToDate", "You have the latest version.", "Tienes la última versión.");
        Add("base.checkFailed", "Couldn't check. Try again later.", "No se ha podido comprobar. Prueba más tarde.");
        Add("base.help", "Bugs and ideas", "Errores e ideas");
        Add("base.helpText", "They are written on GitHub, where anyone can read them. Leave out private data.", "Se escriben en GitHub, donde los puede leer cualquiera. No pongas datos privados.");
        Add("base.report", "Report a bug or suggest something", "Avisar de un error o proponer algo");
        Add("base.license", "Free to use, also at work. Selling it is not allowed.", "Uso gratuito, también en el trabajo. No se puede vender.");
        Add("base.seeLicense", "License", "Licencia");
        Add("base.found", "Version {0} is out", "Ha salido la versión {0}");
        Add("base.foundShort", "New version {0}", "Versión nueva {0}");
        Add("base.keepTitle", "To update and keep your data", "Para actualizar sin perder tus datos");
        Add("base.keep", "1.  Close the app.\n2.  Download the new version and unzip it.\n3.  Put the new MonitorSwitch.exe in the place of the old one.", "1.  Cierra la app.\n2.  Descarga la versión nueva y descomprímela.\n3.  Pon el MonitorSwitch.exe nuevo en el lugar del antiguo.");
        Add("base.keepData", "Your modes and settings are in modes.json and settings.json, next to the app. Leave them where they are.", "Tus modos y ajustes están en modes.json y settings.json, junto a la app. Déjalos donde están.");
        Add("base.download", "Open the download page", "Abrir la página de descarga");
        Add("base.skip", "Skip this version", "Saltar esta versión");
        Add("base.later", "Later", "Más tarde");
        Add("base.close", "Close", "Cerrar");
        Add("base.openFailed", "Couldn't open the browser.", "No se ha podido abrir el navegador.");
    }
}
