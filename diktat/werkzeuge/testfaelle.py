# Quelle der Testfälle. Erzeugt die Fall-Tabellen (Markdown) und docs/Testprotokoll.xlsx.
# Aufruf: python werkzeuge/testfaelle.py faelle.md docs/Testprotokoll.xlsx  (benötigt openpyxl)
# Danach den Abschnitt "5. Testfälle" in docs/TESTSPEZIFIKATION.md durch faelle.md ersetzen.
import sys
B = []
def blk(code, title, intro): B.append((code, title, intro, []))
def t(wer, prio, test, warum, schritte, erw):
    code = B[-1][0]; n = len(B[-1][3]) + 1
    B[-1][3].append((f"{code}{n:02d}", wer, prio, test, warum, schritte, erw))

blk("A", "Installation und erster Start", "Ziel: Die App lässt sich ohne Adminrechte einrichten und findet ihr Modell.")
t("IT", "Muss", "Programmordner prüfen", "Sicherstellen, dass die ausgelieferte Version unverändert ist.",
  "ZIP entpacken. In PowerShell `Get-FileHash .\\Diktat\\Diktat.exe` ausführen und mit der mitgelieferten Prüfsumme vergleichen.",
  "Prüfsumme stimmt überein.")
t("P", "Muss", "Erster Start ohne Adminrechte", "Die App soll ohne Installation und ohne Adminrechte laufen.",
  "`Diktat.exe` mit normalem Benutzerkonto per Doppelklick starten.",
  "Fenster öffnet sich ohne Rückfrage nach Adminrechten. Ein Mikrofon-Symbol erscheint am unteren Bildschirmrand, ein Symbol im Infobereich der Taskleiste.")
t("P", "Muss", "Modell bereitstellen", "Ohne Modell keine Erkennung; der Weg dorthin muss klappen.",
  "Einstellungen → Spracherkennung → „Parakeet-Modell herunterladen“ (oder das von der IT bereitgestellte Modell verwenden).",
  "Nach Download und Entpacken steht oben „🎤 Bereit“. Unter Spracherkennung steht „✔ Parakeet-Modell vorhanden“.")
t("P", "Muss", "Mikrofon wählen", "Am Arbeitsplatz gibt es oft mehrere Geräte (Headset, Webcam, Notebook).",
  "Einstellungen → Mikrofon → Gerät: das Headset wählen. „Speichern & übernehmen“.",
  "Beim Sprechen bewegt sich der Pegelbalken am Mikrofon-Symbol.")
t("P", "Soll", "Zweiter Start", "Doppelte Instanzen würden das Tastenkürzel blockieren.",
  "Während Diktat läuft, `Diktat.exe` noch einmal starten.",
  "Es startet keine zweite App; das vorhandene Fenster kommt nach vorn.")
t("P", "Soll", "Autostart", "Für den Alltag soll Diktat nach der Anmeldung bereitstehen.",
  "„Mit Windows starten“ anhaken, abmelden, wieder anmelden.",
  "Diktat startet ohne Fenster nur mit Symbol im Infobereich und dem Mikrofon-Symbol und ist bereit.")

blk("B", "Bedienung", "Ziel: Starten und Stoppen funktioniert zuverlässig auf allen vorgesehenen Wegen.")
t("P", "Muss", "Kurz drücken = an/aus", "Hauptbedienweg für längeres Diktieren.",
  "In LibreOffice Writer den Cursor setzen. Pause-Taste (bzw. das gewählte Kürzel) kurz drücken, einen Satz sprechen, kurz warten, Taste erneut kurz drücken.",
  "Start- und Endton. Symbol rot während der Aufnahme, danach blau. Der Satz steht im Dokument.")
t("P", "Muss", "Halten = sprechen", "Für kurze Einwürfe ohne zweiten Tastendruck.",
  "Taste gedrückt halten, einen Satz sprechen, loslassen.",
  "Aufnahme läuft nur, solange die Taste gedrückt ist. Der Satz erscheint kurz nach dem Loslassen.")
t("P", "Muss", "Klick auf das Mikrofon-Symbol", "Bedienweg ohne Tastatur, und Ausweg, wenn Citrix das Kürzel abfängt.",
  "In Writer klicken, dann auf das Mikrofon-Symbol klicken, sprechen, erneut klicken.",
  "Text landet in Writer (nicht im Diktat-Fenster). Der Cursor in Writer bleibt erhalten.")
t("P", "Soll", "Eigenes Tastenkürzel", "Jede Person soll das Kürzel wählen können, das zu ihr passt, z. B. ein Fußschalter.",
  "Einstellungen → Bedienung → „Neue Taste drücken …“, gewünschte Taste oder Kombination drücken, speichern. Damit B01 wiederholen.",
  "Das neue Kürzel funktioniert; das alte nicht mehr.")
t("P", "Soll", "Modus Halten bzw. Umschalten", "Manche Menschen können eine Taste nicht halten, andere wollen kein Umschalten.",
  "Verhalten auf „Umschalten“ stellen, B02 versuchen. Dann auf „Halten“ stellen, B01 versuchen.",
  "Im Modus Umschalten startet ein Druck und ein zweiter stoppt; im Modus Halten zählt nur das Halten.")
t("P", "Soll", "Symbol verschieben", "Das Symbol darf keine Arbeitsfläche verdecken.",
  "Mikrofon-Symbol mit gedrückter Maustaste an eine andere Stelle ziehen. App beenden und neu starten.",
  "Symbol bleibt an der neuen Stelle, auch nach dem Neustart.")
t("P", "Kann", "Bedienung über den Infobereich", "Zusätzlicher Weg, falls Symbol ausgeblendet ist.",
  "Rechtsklick auf das Symbol im Infobereich → „Diktat starten“.",
  "Diktat startet; der Menüpunkt heißt danach „Diktat beenden“.")

blk("C", "Erkennungsqualität", "Ziel: Der Text ist so gut, dass Nacharbeiten weniger Zeit kostet als Tippen. Gemessen wird mit dem Standardtext aus Abschnitt 9.")
t("P", "Muss", "Standardtext vorlesen", "Ein immer gleicher Text macht Ergebnisse vergleichbar: zwischen Personen, Mikrofonen, Versionen.",
  "Den Standardtext (Abschnitt 9) in normalem Tempo in ein leeres Writer-Dokument diktieren. Danach Fehler zählen (Anleitung Abschnitt 9).",
  "Höchstens 5 Fehler je 100 Wörter (Ziel). Ergebnis und Mikrofon im Protokoll notieren.")
t("P", "Muss", "Eigene Alltagstexte", "Der Standardtext enthält nicht die eigene Fachsprache.",
  "Drei typische Texte aus dem eigenen Arbeitsalltag diktieren (ohne echte personenbezogene Daten).",
  "Text ist brauchbar. Häufige Fehler als „gesagt → erkannt“ notieren; daraus werden Ersetzungen.")
t("P", "Muss", "Zahlen, Daten, Uhrzeiten, Beträge", "Gerade diese Angaben müssen stimmen und sind für Erkennung schwierig.",
  "Diktieren: „Am 3. März 2027 um 14:30 Uhr, Aktenzeichen 12 345, Betrag 1.250,50 Euro.“",
  "Zahlen sind korrekt; Schreibweise (Ziffern/Wörter) notieren.")
t("P", "Soll", "Leise sprechen", "Manche Menschen sprechen leise oder mit wenig Kraft.",
  "Einen Absatz deutlich leiser als normal diktieren. Falls schlecht: Empfindlichkeit auf 4–5 und ggf. Verstärkung erhöhen, wiederholen.",
  "Mit angepasster Einstellung wird der Text vollständig erkannt.")
t("P", "Soll", "Störgeräusche", "Im Büro telefonieren Kolleginnen, Tastaturen klappern.",
  "Einen Absatz diktieren, während im Raum gesprochen wird oder Radio läuft.",
  "Fremde Gespräche erscheinen nicht oder kaum als Text. Falls doch: Empfindlichkeit senken und notieren.")
t("P", "Soll", "Stille ohne Text", "Bei Pausen darf kein erfundener Text erscheinen.",
  "Diktat starten, 30 Sekunden nichts sagen, stoppen.",
  "Es erscheint kein Text.")
t("P", "Kann", "Englische Fachbegriffe", "Dienstliche Texte enthalten oft englische Begriffe.",
  "„Das Update für den Workspace-Client kommt per Software Center.“",
  "Begriffe erkannt; Schreibweise notieren.")
t("P", "Kann", "Vergleich Whisper", "Prüfen, ob Whisper für die eigene Fachsprache besser ist.",
  "Einstellungen → Spracherkennung → Whisper (Modell small). C01 wiederholen.",
  "Fehlerzahl und Wartezeit im Protokoll notieren. Erwartung: deutlich langsamer.")

blk("D", "Tempo und Fließtext", "Ziel: Der Text kommt zügig und vollständig, auch bei langem, flüssigem Sprechen. (Hier lag der Fehler im ersten Pilot.)")
t("P", "Muss", "Wartezeit je Satz", "Zu lange Wartezeit unterbricht den Gedankenfluss.",
  "Einen Satz sprechen, kurze Pause, und schätzen, wie lange es bis zum Erscheinen dauert.",
  "Mit Parakeet höchstens etwa 2 Sekunden nach Satzende.")
t("P", "Muss", "Flüssig ohne Pausen", "Bei flüssigem Sprechen kam im ersten Pilot lange kein Text.",
  "Eine Minute ohne bewusste Pausen sprechen (z. B. einen Zeitungsartikel vorlesen).",
  "Text erscheint fortlaufend, etwa alle 5 Sekunden, nicht erst am Ende. Der Balken am Symbol leuchtet beim Sprechen hell.")
t("P", "Muss", "5 Minuten am Stück", "Längere Diktate dürfen nichts verlieren.",
  "Fünf Minuten zusammenhängend diktieren.",
  "Kein Satz fehlt, Reihenfolge stimmt, App bleibt bedienbar.")
t("P", "Soll", "Rechner bleibt bedienbar", "Die Erkennung darf andere Arbeit nicht ausbremsen.",
  "Während des Diktats in einem anderen Programm scrollen oder eine Datei öffnen.",
  "Keine spürbaren Hänger.")

blk("E", "Einfügen in Programme", "Ziel: Der Text kommt überall richtig an, wo er gebraucht wird, mit allen Sonderzeichen.")
t("P", "Muss", "Testtext LibreOffice lokal", "Prüft Umlaute, ß, € und Anführungszeichen ohne Sprechen.",
  "Diktat-Fenster → „Testtext in 3 Sekunden einfügen“, sofort in Writer klicken.",
  "Genau: `Test: äöü ÄÖÜ ß € – „Anführung“ 123`")
t("P", "Muss", "LibreOffice Writer lokal diktieren", "Hauptanwendung.",
  "Zwei Absätze diktieren, mit „neuer Absatz“ dazwischen.",
  "Text korrekt, Absatz an der richtigen Stelle. Autokorrektur von LibreOffice stört nicht.")
t("P", "Soll", "LibreOffice Calc", "Eingaben in Tabellenzellen.",
  "In eine Zelle klicken, ein Wort diktieren, „Eingabe“ sagen.",
  "Wort steht in der Zelle; der Cursor springt in die nächste Zeile.")
t("P", "Muss", "Citrix Workspace App", "Zweite Hauptanwendung.",
  "In der Citrix-Sitzung LibreOffice öffnen. Testtext (E01) und ein Diktat wiederholen.",
  "Testtext exakt; Diktat vollständig. Bei Fehlern: Profil `wfica32` Verzögerung erhöhen (Abschnitt 7).")
t("P", "Muss", "Citrix im Browser", "Zugang ohne Workspace App.",
  "Citrix über den Browser öffnen. E01 und ein Diktat wiederholen.",
  "Wie E04. Bei Fehlern Browser-Profil anlegen, z. B. `msedge | Tippen | 5`.")
t("P", "Soll", "Citrix im Vollbild", "Im Vollbild fängt Citrix Tastenkürzel ab.",
  "Citrix-Fenster auf Vollbild, dann B01 und B03 versuchen.",
  "Mindestens einer der Wege funktioniert. Notieren, welcher.")
t("P", "Soll", "Browser-Formular und E-Mail", "Typische weitere Eingabefelder.",
  "In ein Textfeld einer Webseite und in eine neue E-Mail diktieren.",
  "Text kommt korrekt an.")
t("P", "Soll", "Modus Zwischenablage", "Alternative bei Problemen mit Tippen.",
  "Etwas Eigenes in die Zwischenablage kopieren. Einstellungen → „Einfügen über Zwischenablage“. Einen Satz diktieren, danach Strg+V in einem leeren Dokument.",
  "Diktat erscheint korrekt; danach fügt Strg+V wieder den eigenen, vorher kopierten Inhalt ein.")
t("P", "Soll", "Fensterwechsel während des Diktats", "Text darf nicht im falschen Fenster landen.",
  "Diktat starten, Satz sprechen, sofort in ein anderes Fenster klicken.",
  "Text landet im Fenster, das beim Einfügen aktiv ist. Verhalten notieren und bewerten, ob das so passt.")

blk("F", "Sprachbefehle", "Ziel: Befehle wirken, wenn sie allein gesagt werden, und nur dann.")
t("P", "Muss", "neuer Absatz / neue Zeile", "Häufigster Befehl.",
  "„Erster Satz. Neuer Absatz. Zweiter Satz. Neue Zeile. Dritter Satz.“",
  "Absatz und Zeilenumbruch an den richtigen Stellen; die Befehlswörter stehen nicht im Text.")
t("P", "Muss", "lösch das", "Schnelle Korrektur.",
  "Einen Satz diktieren, Pause, „lösch das“.",
  "Der zuletzt eingefügte Satz verschwindet, sonst nichts.")
t("P", "Soll", "rückgängig / wiederherstellen", "Rückgriff auf die Funktionen des Programms.",
  "„rückgängig“, dann „wiederherstellen“.",
  "Wirkt wie Strg+Z bzw. Strg+Y.")
t("P", "Soll", "Markieren, kopieren, einfügen, speichern", "Bedienung ohne Hände.",
  "Nacheinander „alles markieren“, „kopieren“, in ein neues Dokument wechseln, „einfügen“, „speichern“.",
  "Jeder Befehl wirkt wie die zugehörige Tastenkombination.")
t("P", "Soll", "Tabulator, Eingabe, Rücktaste, Wort löschen", "Feinkorrektur und Formulare.",
  "Jeden Befehl einzeln sagen.",
  "Entsprechende Taste wirkt.")
t("P", "Muss", "Kein Befehl mitten im Satz", "„einfügen“ im Satz darf kein Strg+V auslösen.",
  "„Bitte die Anlage einfügen und speichern.“",
  "Der Satz erscheint als Text; nichts wird eingefügt oder gespeichert.")
t("P", "Soll", "Diktat beenden", "Stopp ohne Taste.",
  "„Diktat beenden“ sagen.",
  "Aufnahme stoppt.")
t("P", "Kann", "Satzzeichen ansagen", "Für Personen, die Zeichensetzung selbst bestimmen wollen.",
  "Einstellung „Satzzeichen ansagen“ ein. „Hallo Komma wie geht es dir Fragezeichen“.",
  "„Hallo, wie geht es dir?“")

blk("G", "Bausteine, Ersetzungen, Wörterbuch, Verlauf", "Ziel: Wiederkehrendes und Fachbegriffe lassen sich selbst einrichten.")
t("P", "Muss", "Baustein einfügen", "Spart Zeit bei Standardtexten.",
  "„Baustein Grußformel“, danach „Baustein Datum“.",
  "„Mit freundlichen Grüßen“ und das heutige Datum erscheinen.")
t("P", "Soll", "Eigener Baustein", "Jede Person hat eigene Standardtexte.",
  "Reiter Wörterbuch & Bausteine → Textbausteine: `Rückruf => Ich rufe Sie heute bis {uhrzeit} zurück.` Speichern und „Baustein Rückruf“ sagen.",
  "Text mit aktueller Uhrzeit erscheint.")
t("P", "Muss", "Ersetzung", "Korrigiert Fachbegriffe, die immer gleich falsch erkannt werden.",
  "Ersetzungen: einen in C02 notierten Fehler eintragen, z. B. `S G B neun => SGB IX`. Speichern, Begriff diktieren.",
  "Der Begriff erscheint richtig.")
t("P", "Soll", "Verlauf", "Zuletzt erkannte Texte sollen erneut nutzbar sein.",
  "Im Reiter Diktat den Verlauf ansehen, einen Eintrag erneut einfügen.",
  "Eintrag erscheint im Zielprogramm. Nach Beenden der App ist der Verlauf leer.")
t("P", "Kann", "Wörterbuch (nur Whisper)", "Whisper kann Fachbegriffe vorab kennen.",
  "Mit Whisper: Begriff ins Wörterbuch, diktieren.",
  "Schreibweise verbessert sich.")

blk("H", "Anzeige und Barrierefreiheit", "Ziel: Die App passt sich an die Bedürfnisse der Person an.")
t("P", "Muss", "Größe des Fensters", "Große Schrift für Menschen mit Sehbeeinträchtigung.",
  "Einstellungen → Anzeige & Start → „Größe dieses Fensters“ auf das Maximum.",
  "Alles wird größer, nichts wird abgeschnitten.")
t("P", "Muss", "Größe des Mikrofon-Symbols", "Zustand muss aus dem Augenwinkel erkennbar sein.",
  "„Größe Mikrofon-Symbol“ verändern.",
  "Symbol wird größer bzw. kleiner, Zustandsfarben bleiben gut unterscheidbar.")
t("P", "Soll", "Töne", "Rückmeldung ohne Hinsehen.",
  "„Töne bei Start und Ende“ ein- und ausschalten.",
  "Töne entsprechend hörbar bzw. still.")
t("P", "Soll", "Bedienung des Fensters per Tastatur", "Nicht jede Person kann eine Maus bedienen.",
  "Im Diktat-Fenster nur mit Tab, Umschalt+Tab, Leertaste und Pfeiltasten Einstellungen ändern und speichern.",
  "Alle Elemente erreichbar; der Fokus ist sichtbar.")
t("P", "Kann", "Bildschirmleser", "Falls am Arbeitsplatz ein Bildschirmleser (z. B. NVDA) genutzt wird.",
  "Mit Bildschirmleser durch das Fenster navigieren.",
  "Beschriftungen werden vorgelesen. Probleme notieren.")
t("P", "Soll", "Farben und Zustände", "Rot/Grün-Schwäche u. Ä.",
  "Zustände bereit / hört zu / verarbeitet beobachten.",
  "Zustand ist auch ohne Farbe erkennbar (Symbol/Text). Wenn nicht: notieren.")

blk("I", "Robustheit", "Ziel: Störungen im Alltag führen nicht zu Absturz, Datenverlust oder hängenbleibendem Mikrofon.")
t("P", "Muss", "Headset abziehen", "Kommt im Alltag vor.",
  "Während des Diktats das Headset abziehen, später wieder anstecken und neu starten.",
  "Verständliche Meldung, kein Absturz. Nach erneutem Start funktioniert es wieder (ggf. Gerät neu wählen).")
t("P", "Muss", "Bildschirm sperren", "Die Aufnahme darf nicht unbemerkt weiterlaufen.",
  "Während des Diktats Win+L drücken, wieder anmelden.",
  "Verhalten notieren: Läuft die Aufnahme weiter? Erwartung: Nach dem Entsperren ist klar erkennbar, ob aufgenommen wird.")
t("P", "Soll", "Ruhezustand", "Laptop zuklappen, Standby.",
  "Rechner in den Energiesparmodus und zurück.",
  "Diktat funktioniert danach ohne Neustart oder meldet klar, was zu tun ist.")
t("P", "Soll", "Ganzer Arbeitstag", "Speicherlecks und Hänger zeigen sich erst nach Stunden.",
  "Diktat einen ganzen Tag laufen lassen und immer wieder nutzen.",
  "Keine Verlangsamung, kein Absturz. Im Task-Manager am Abend Arbeitsspeicher notieren (erwartet: etwa 1 GB mit Parakeet).")
t("P", "Soll", "Belegtes Tastenkürzel", "Ein anderes Programm kann dasselbe Kürzel nutzen.",
  "Als Kürzel eine Kombination wählen, die ein anderes laufendes Programm schon nutzt (z. B. das Kürzel eines Screenshot-Werkzeugs).",
  "Klare Meldung „Tastenkürzel ist bereits belegt“.")

blk("J", "Datenschutz und Sicherheit (IT)", "Ziel: Die Zusagen aus VERFAHREN.md lassen sich nachprüfen.")
t("IT", "Muss", "Keine Netzwerkverbindung", "Kernaussage für Datenschutz: Audio verlässt den Rechner nicht.",
  "Ressourcenmonitor → Netzwerk, nach `Diktat.exe` filtern. 2 Minuten diktieren. Alternativ ausgehende Firewall-Regel für `Diktat.exe` setzen und diktieren.",
  "Keine Verbindung während des Diktats; mit Firewall-Sperre funktioniert das Diktat weiter.")
t("IT", "Muss", "Keine Audiodateien", "Aufnahmen dürfen nicht gespeichert werden.",
  "Nach einem Diktat `%APPDATA%\\Diktat`, `%LOCALAPPDATA%\\Diktat` und `%TEMP%` nach neuen `.wav`/`.mp3`-Dateien durchsuchen.",
  "Keine Audiodateien.")
t("IT", "Muss", "Protokoll ohne Inhalte", "Das Protokoll muss ohne Bedenken an den Support gehen können.",
  "Einen Satz mit einem markanten Wort diktieren. `protokoll.log` öffnen und nach dem Wort suchen.",
  "Wort steht nicht im Protokoll (Einstellung „Diktierte Texte ins Protokoll schreiben“ aus).")
t("IT", "Muss", "Kein Mitlesen der Tastatur", "Diktat darf kein Keylogger sein.",
  "Im Quellcode nach `SetWindowsHookEx` suchen (z. B. `findstr /s SetWindowsHookEx src\\*.cs`) und `RegisterHotKey` in `src/Win32.cs` ansehen.",
  "Kein Treffer für `SetWindowsHookEx`; nur `RegisterHotKey` für das gewählte Kürzel.")
t("IT", "Muss", "Virenscanner", "Muss vor der Verteilung geklärt sein.",
  "Programmordner mit dem Haus-Scanner prüfen. Bei Fund: Fundname, betroffene Datei, Prüfsumme notieren.",
  "Kein Fund oder dokumentierte Bewertung als Fehlalarm durch die IT-Sicherheit.")
t("IT", "Soll", "Rechte", "Die App soll mit Standardrechten auskommen.",
  "Unter einem Standardkonto ohne lokale Adminrechte alle Muss-Tests aus A und B wiederholen.",
  "Alles funktioniert.")

blk("K", "Zentrale Bereitstellung (IT)", "Ziel: Die IT kann Diktat für viele Arbeitsplätze einheitlich bereitstellen.")
t("IT", "Muss", "Interne Modellquelle", "Unabhängigkeit von Internetquellen.",
  "Modellordner auf eine Freigabe legen, in `diktat-standard.json` `ModelSource` setzen, bei einem Benutzer ohne Modell „Parakeet-Modell herunterladen“.",
  "Modell wird von der Freigabe geholt; kein Internetzugriff.")
t("IT", "Muss", "Beschädigte Modelldatei", "Prüfsummenkontrolle muss greifen.",
  "Auf einer Testfreigabe eine Modelldatei abschneiden oder verändern, dann K01 wiederholen.",
  "Meldung „Prüfsumme … stimmt nicht“; nichts wird übernommen.")
t("IT", "Soll", "Modell im Programmordner", "Variante ganz ohne Download.",
  "Modellordner nach `<Programmordner>\\modelle\\` legen, Benutzer ohne Modell anmelden.",
  "Diktat ist sofort bereit.")
t("IT", "Soll", "Vorgaben", "Einheitlicher Start für neue Benutzer.",
  "`diktat-standard.json` neben die Exe legen, bei einem neuen Benutzer starten.",
  "Einstellungen entsprechen den Vorgaben; der Benutzer kann sie ändern.")
t("IT", "Soll", "Gemeinsame Listen", "Fachbegriffe und Bausteine zentral pflegen.",
  "`diktat-gemeinsam.json` mit einer Ersetzung und einem Baustein auf einer Freigabe (Leserecht für Benutzer), `SharedFile` setzen, starten.",
  "Ersetzung und Baustein wirken; der Benutzer kann sie nicht ändern, aber eigene ergänzen.")
t("IT", "Soll", "Roaming-Profil", "Einstellungen sollen dem Benutzer folgen.",
  "Einstellungen ändern, an einem anderen Rechner anmelden.",
  "Einstellungen sind dort vorhanden (das Modell muss dort bereitstehen).")
t("IT", "Kann", "Softwareverteilung", "Ausrollen über das hauseigene Werkzeug.",
  "Ordner per Softwareverteilung ausrollen, Verknüpfung im Startmenü anlegen.",
  "Benutzer kann Diktat ohne weitere Schritte starten.")

blk("L", "Citrix-Sitzung und eLux (IT, sofern verfügbar)", "Ziel: Klären, ob Diktat in der Sitzung tragfähig läuft. Voraussetzung für Thin Clients.")
t("IT", "Soll", "Mikrofon in der Sitzung", "Ohne Audioumleitung kein Diktat auf eLux.",
  "Diktat auf dem VDA bereitstellen. Vom eLux-Client aus anmelden, Diktat starten, sprechen.",
  "Pegelbalken bewegt sich; Text erscheint.")
t("IT", "Soll", "Rechenlast", "Viele Sitzungen teilen sich die CPU.",
  "Während eines Diktats CPU-Last des VDA beobachten; wenn möglich mit 2–3 gleichzeitig Diktierenden.",
  "Wartezeit je Satz und CPU-Spitzen notieren. Grundlage für die Entscheidung über den Server-Modus.")
t("IT", "Soll", "Arbeitsspeicher je Sitzung", "Sitzungsdichte des VDA einplanen.",
  "Arbeitsspeicher von `Diktat.exe` in der Sitzung notieren.",
  "Wert notiert (erwartet etwa 1 GB).")

blk("M", "Alltagstest", "Ziel: Klären, ob Diktat im echten Arbeitsalltag hilft. Dauer: mindestens 2 Wochen.")
t("P", "Muss", "Nutzung im Alltag", "Kurze Tests zeigen nicht, ob das Werkzeug auf Dauer trägt.",
  "Zwei Wochen lang für alle geeigneten Texte nutzen. Probleme sofort mit Datum notieren (Vorlage Abschnitt 8).",
  "Fragebogen (Abschnitt 6) am Ende ausgefüllt.")


def md():
    out = []
    for code, title, intro, cases in B:
        out.append(f"### {code} – {title}\n\n{intro}\n")
        out.append("| ID | Wer | Prio | Test | So geht's | Erwartetes Ergebnis |\n|---|---|---|---|---|---|")
        for (i, wer, prio, test, warum, schr, erw) in cases:
            cell = lambda x: x.replace("|", "\\|").replace("\n", " ")
            out.append(f"| {i} | {wer} | {prio} | **{cell(test)}**<br>*Warum:* {cell(warum)} | {cell(schr)} | {cell(erw)} |")
        out.append("")
    return "\n".join(out)

def xlsx(path):
    from openpyxl import Workbook
    from openpyxl.styles import Font, Alignment, PatternFill, Border, Side
    from openpyxl.worksheet.datavalidation import DataValidation
    wb = Workbook(); ws = wb.active; ws.title = "Testprotokoll"
    head = ["ID", "Bereich", "Wer", "Prio", "Test", "Warum", "So geht's", "Erwartetes Ergebnis", "Ergebnis", "Schwere", "Bemerkung / Beobachtung", "Datum", "Version"]
    ws.append(["Diktat – Testprotokoll   ·   Tester/in: ____________   ·   Arbeitsplatz/Steckbrief siehe Blatt 2   ·   Ergebnis: OK / Teilweise / Fehler / Nicht getestet"])
    ws.append(head)
    thin = Side(style="thin", color="BBBBBB")
    for c in ws[2]:
        c.font = Font(bold=True, color="FFFFFF"); c.fill = PatternFill("solid", fgColor="2F5597"); c.alignment = Alignment(wrap_text=True, vertical="top")
    ws["A1"].font = Font(bold=True, size=13)
    for code, title, intro, cases in B:
        for (i, wer, prio, test, warum, schr, erw) in cases:
            ws.append([i, title, wer, prio, test, warum, schr.replace("`", ""), erw.replace("`", ""), "", "", "", "", ""])
    widths = [7, 22, 6, 7, 28, 34, 50, 42, 14, 10, 40, 11, 9]
    for idx, w in enumerate(widths):
        ws.column_dimensions[chr(65 + idx)].width = w
    for row in ws.iter_rows(min_row=3):
        for c in row:
            c.alignment = Alignment(wrap_text=True, vertical="top"); c.border = Border(top=thin, bottom=thin, left=thin, right=thin)
        if row[3].value == "Muss": row[3].font = Font(bold=True)
    dv = DataValidation(type="list", formula1='"OK,Teilweise,Fehler,Nicht getestet"', allow_blank=True)
    dv2 = DataValidation(type="list", formula1='"A – blockiert,B – stört,C – Schönheit"', allow_blank=True)
    ws.add_data_validation(dv); ws.add_data_validation(dv2)
    n = ws.max_row
    dv.add(f"I3:I{n}"); dv2.add(f"J3:J{n}")
    from openpyxl.formatting.rule import CellIsRule
    ws.conditional_formatting.add(f"I3:I{n}", CellIsRule(operator="equal", formula=['"OK"'], fill=PatternFill("solid", fgColor="C6EFCE")))
    ws.conditional_formatting.add(f"I3:I{n}", CellIsRule(operator="equal", formula=['"Teilweise"'], fill=PatternFill("solid", fgColor="FFEB9C")))
    ws.conditional_formatting.add(f"I3:I{n}", CellIsRule(operator="equal", formula=['"Fehler"'], fill=PatternFill("solid", fgColor="FFC7CE")))
    ws.freeze_panes = "B3"; ws.auto_filter.ref = f"A2:M{n}"
    ws.page_setup.orientation = "landscape"; ws.page_setup.fitToWidth = 1; ws.page_setup.fitToHeight = 0
    ws.sheet_properties.pageSetUpPr.fitToPage = True; ws.print_title_rows = "2:2"

    s2 = wb.create_sheet("Steckbrief")
    rows = [("Angabe", "Eintrag"), ("Name Tester/in (oder Kürzel)", ""), ("Datum Testbeginn", ""), ("Diktat-Version (Fenster → Befehle & Hilfe → Über)", ""),
            ("Erkennung / Modell", "Parakeet V3"), ("Rechner (Modell, CPU, Arbeitsspeicher)", ""), ("Windows-Version", ""),
            ("Mikrofon (Hersteller, Typ, kabelgebunden/Funk)", ""), ("LibreOffice-Version", ""), ("Citrix Workspace App Version / Browser", ""),
            ("Umgebung (Einzelbüro, Großraum, Homeoffice)", ""), ("Tastenkürzel / Modus", ""), ("Empfindlichkeit / Verstärkung", ""),
            ("Besondere Anforderungen (z. B. Bildschirmleser, Fußschalter)", "")]
    for r in rows: s2.append(r)
    s2.column_dimensions["A"].width = 55; s2.column_dimensions["B"].width = 60
    for c in s2[1]: c.font = Font(bold=True)

    s3 = wb.create_sheet("Standardtext")
    s3.append(["Gezählt", "Anzahl"])
    for r in [("Wörter im Standardtext", 112), ("Falsche Wörter", ""), ("Fehlende Wörter", ""), ("Überzählige Wörter", ""), ("Fehler je 100 Wörter", "=ROUND((B3+B4+B5)/B2*100,1)"), ("Ziel", "≤ 5")]:
        s3.append(r)
    s3.column_dimensions["A"].width = 30; s3.column_dimensions["B"].width = 12
    for c in s3[1]: c.font = Font(bold=True)

    s4 = wb.create_sheet("Fragebogen")
    s4.append(["Aussage", "1 = trifft gar nicht zu … 5 = trifft voll zu", "Bemerkung"])
    for q in FRAGEN: s4.append([q, "", ""])
    s4.column_dimensions["A"].width = 70; s4.column_dimensions["B"].width = 20; s4.column_dimensions["C"].width = 50
    dv3 = DataValidation(type="list", formula1='"1,2,3,4,5"', allow_blank=True); s4.add_data_validation(dv3); dv3.add(f"B2:B{len(FRAGEN)+1}")
    for c in s4[1]: c.font = Font(bold=True)
    for row in s4.iter_rows(min_row=2):
        for c in row: c.alignment = Alignment(wrap_text=True, vertical="top")
    wb.save(path)

FRAGEN = [
    "Diktat erleichtert mir die Arbeit spürbar.",
    "Mit Diktat bin ich insgesamt schneller als mit der Tastatur (inklusive Korrigieren).",
    "Die Erkennung ist für meine Texte gut genug.",
    "Der Text erscheint schnell genug.",
    "Das Starten und Stoppen ist für mich einfach.",
    "Ich sehe bzw. höre jederzeit, ob Diktat zuhört.",
    "Das Einfügen in LibreOffice klappt zuverlässig.",
    "Das Einfügen in Citrix klappt zuverlässig.",
    "Ich kann die Einstellungen an meine Bedürfnisse anpassen.",
    "Ich möchte Diktat nach dem Pilot weiter nutzen.",
    "Ich würde Diktat Kolleginnen und Kollegen empfehlen.",
]

if __name__ == "__main__":
    open(sys.argv[1], "w").write(md())
    xlsx(sys.argv[2])
    print(sum(len(b[3]) for b in B), "Testfälle;", sum(1 for b in B for c in b[3] if c[2] == "Muss"), "Muss")
