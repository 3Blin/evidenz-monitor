# Grundsatzentscheidungen (ADRs)

Jede Entscheidung mit Ausgangslage, Entscheidung, Begründung und Folgen. Was ein ADR ist, steht im [Glossar](GLOSSAR.md). Neue Entscheidungen werden unten mit fortlaufender Nummer angehängt. Überholte Entscheidungen werden nicht gelöscht, sondern als „ersetzt durch …“ markiert. So bleibt nachvollziehbar, warum etwas einmal anders war.

---

## 0001 Erkennung lokal auf dem Arbeitsplatz
**Datum:** 28.12.2026 · **Status:** angenommen

**Ausgangslage:** Diktiert werden dienstliche Inhalte, unter Umständen auch personenbezogene Daten. Cloud-Dienste wie Wispr Flow oder Superwhisper Cloud schicken die Aufnahme an fremde Server.

**Entscheidung:** Die Erkennung läuft standardmäßig auf dem eigenen Rechner. Ein Server im eigenen Netz ist als Option vorbereitet (ADR 0008). Ein Cloud-Dienst ist nicht vorgesehen.

**Begründung:** Ohne Datenübertragung entfallen Auftragsverarbeitung, Drittlandtransfer und Transportverschlüsselung als Prüfpunkte. Die Freigabe wird dadurch erheblich einfacher. Seit es Modelle gibt, die auf der CPU schnell genug sind (ADR 0003), ist das ohne Qualitätsverlust möglich.

**Folgen:** Das Modell (rund 640 MB) muss auf jedem Rechner liegen oder zentral bereitgestellt werden (ADR 0007). Die Rechenlast entsteht am Arbeitsplatz bzw. auf dem Citrix-Server.

## 0002 .NET mit Avalonia, Auslieferung ohne Installation
**Datum:** 28.12.2026 · **Status:** angenommen

**Ausgangslage:** Die App muss unter Windows laufen, ohne Adminrechte installierbar sein und sich von einer anderen Stelle im Haus übernehmen lassen.

**Entscheidung:** C# auf .NET mit der Oberfläche Avalonia. Die .NET-Laufzeit liegt im Programmordner („self-contained“). Ein Installer entfällt.

**Begründung:** C#/.NET ist im Windows-Umfeld weit verbreitet. Die Chance ist hoch, dass im Haus oder bei einem Dienstleister jemand den Code pflegen kann. Python wäre für Spracherkennung naheliegend, lässt sich aber schwer als sauberes Windows-Programm ausliefern und wird von Virenscannern als gepackte Exe besonders oft gemeldet. Avalonia lässt sich auch unter Linux bauen und testen.

**Folgen:** Der Programmordner ist rund 120 MB groß. Für die .NET-Version gilt der Pflegezeitraum von Microsoft. .NET 8 wird seit November 2026 nicht mehr gepflegt; die Umstellung auf .NET 10 steht aus.

## 0003 Parakeet als Standard-Erkennung, Whisper als Alternative
**Datum:** 28.12.2026 · **Status:** angenommen

**Ausgangslage:** Die Arbeitsplätze haben keine Grafikkarte. Whisper liefert gute Qualität, ist auf der CPU aber langsam: Messung auf 4 Kernen *large-v3-turbo* rund 38 s je Satz.

**Entscheidung:** Standard ist **Parakeet TDT 0.6B v3** (int8, über sherpa-onnx). Whisper bleibt wählbar.

**Begründung:** Parakeet braucht 0,1–0,5 s je Satz bei vergleichbarer Qualität im Deutschen, setzt Satzzeichen selbst und halluziniert kaum. Whisper bleibt für den Fall erhalten, dass ein Wörterbuch für Fachbegriffe wichtiger ist als Tempo.

**Folgen:** Mit Parakeet wirkt das Wörterbuch nicht. Fachbegriffe werden über *Ersetzungen* korrigiert. Die Namensnennung (CC-BY-4.0) muss in der App stehen.

## 0004 Tastenkürzel über RegisterHotKey, kein Tastatur-Hook
**Datum:** 28.12.2026 · **Status:** angenommen

**Ausgangslage:** Ein frei wählbares Kürzel soll das Diktat starten und stoppen, auch durch Halten. Technisch gibt es zwei Wege: das Kürzel bei Windows anmelden (`RegisterHotKey`) oder alle Tastendrücke mitlesen (Tastatur-Hook).

**Entscheidung:** `RegisterHotKey`. Ob die Taste noch gehalten wird, fragt die App gezielt nur für diese Taste ab.

**Begründung:** Ein Hook sieht *jede* Taste, also auch Kennwörter. Das ist das Verhalten eines Keyloggers. Virenscanner und IT-Sicherheit bewerten es zu Recht kritisch. Mit `RegisterHotKey` sieht die App nachweislich nur ihr eigenes Kürzel.

**Folgen:** Kombinationen, die Windows oder ein anderes Programm schon belegt, lassen sich nicht verwenden. Die App meldet das, und man wählt eine andere Taste.

## 0005 Text per Tastatureingabe, Zwischenablage nur bei Bedarf
**Datum:** 28.12.2026 · **Status:** angenommen

**Ausgangslage:** Der Text muss in beliebigen Programmen ankommen, auch im Citrix-Fenster und im Browser.

**Entscheidung:** Standard ist Tippen (`SendInput` mit Unicode-Zeichen). Je Programm (Prozessname) lässt sich stattdessen „Einfügen über die Zwischenablage“ und eine Verzögerung je Zeichen einstellen. Die Zwischenablage wird danach wiederhergestellt.

**Begründung:** Tastatureingaben kommen überall an, wo man auch tippen kann, auch in Citrix-Sitzungen. Die Zwischenablage ist bei langen Texten schneller, überschreibt aber kurz den Inhalt des Benutzers und wird von manchen Citrix-Richtlinien gesperrt.

**Folgen:** Für jede neue Umgebung muss einmal geprüft werden, ob Umlaute richtig ankommen. Dafür gibt es den Knopf „Testtext in 3 Sekunden einfügen“.

## 0006 Auslieferung als Ordner statt als Einzeldatei
**Datum:** 28.12.2026 · **Status:** angenommen

**Ausgangslage:** Eine zuvor gebaute Hilfs-App (gepackte Einzel-Exe) wurde vom Virenscanner gemeldet.

**Entscheidung:** Diktat wird als Ordner mit Exe und DLLs ausgeliefert, mit Versionsangaben in der Exe. Jede Auslieferung erhält SHA-256-Prüfsummen.

**Begründung:** Selbstentpackende Einzeldateien ähneln dem Verfahren, mit dem Schadsoftware sich tarnt. Ein offener Ordner ist für Scanner und für die IT nachvollziehbar.

**Folgen:** Ein dauerhaft sauberer Stand gegenüber Virenscannern ist nur mit einer **Code-Signatur** des Hauses erreichbar. Das ist vor dem Regelbetrieb zu klären.

## 0007 Modelle aus interner Quelle, geprüft per SHA-256
**Datum:** 28.12.2026 · **Status:** angenommen

**Ausgangslage:** Die Modelle liegen bei Dritten (GitHub, Hugging Face). Dass sie dort dauerhaft und unverändert verfügbar bleiben, garantiert niemand. Im Dienstnetz sind diese Adressen oft gesperrt.

**Entscheidung:** Die Einstellung `ModelSource` verweist auf eine interne Ablage (UNC-Pfad oder `https://`). Jede Datei wird gegen eine im Code hinterlegte SHA-256-Prüfsumme geprüft, egal woher sie kommt.

**Begründung:** Eine eigene Kopie macht den Betrieb unabhängig von Dritten. Die Prüfsumme stellt sicher, dass weder ein beschädigter Download noch eine ausgetauschte Datei verwendet wird. Die Lizenzen (CC-BY-4.0, MIT) erlauben die interne Weitergabe.

**Folgen:** Soll eine neue Modellversion verwendet werden, braucht es eine neue Programmversion mit neuer Prüfsumme. Das ist gewollt: Ein Modellwechsel verändert die Erkennung und gehört getestet.

## 0008 Server-Modus vorbereitet, aber standardmäßig aus
**Datum:** 28.12.2026 · **Status:** angenommen, Einsatz in Prüfung

**Ausgangslage:** Auf eLux-Thin-Clients laufen keine Windows-Programme. Diktat muss dann in der Citrix-Sitzung laufen, wo viele Nutzer sich die CPU teilen.

**Entscheidung:** Diktat kann die Abschnitte an einen Erkennungsserver im eigenen Netz schicken, über eine OpenAI-kompatible Schnittstelle. Standardmäßig ist das aus.

**Begründung:** Eine verbreitete, offene Schnittstelle erlaubt die Wahl zwischen mehreren quelloffenen Servern (speaches, whisper.cpp-Server), ohne Diktat anzupassen.

**Folgen:** Audio verlässt den Arbeitsplatz. Vor dem Einsatz müssen DSB und ISB zustimmen, und der Server muss beantragt werden.

## 0009 Pausenerkennung mit Silero VAD und frühem Schneiden
**Datum:** 28.12.2026 · **Status:** angenommen, ersetzt die einfache Lautstärkeerkennung aus 0.9.0

**Ausgangslage:** Rückmeldung aus dem Pilot: Bei allen Modellen kam beim flüssigen Sprechen lange kein Text, dann viel auf einmal. Ursache: Geschnitten wurde nur an Pausen ab 1,2 s, sonst erst nach etwa 25 s. Die Lautstärkeerkennung war zudem anfällig für Raumgeräusche.

**Entscheidung:** Silero VAD entscheidet, ob gesprochen wird. Geschnitten wird an einer deutlichen Pause, ab 4 s Länge schon an 0,3 s Pause, spätestens nach 20 s an der leisesten Stelle.

**Begründung:** Der Text erscheint so alle paar Sekunden, ohne Sätze mitten im Wort zu zerschneiden. Silero ist klein (0,6 MB), schnell und MIT-lizenziert.

**Folgen:** Sehr kurze Abschnitte haben weniger Satzzusammenhang, deshalb kann die Groß- und Kleinschreibung am Abschnittsanfang gelegentlich abweichen. Die Datei `silero_vad.onnx` wird mitgeliefert. Fehlt sie, greift die alte Lautstärkeerkennung.
