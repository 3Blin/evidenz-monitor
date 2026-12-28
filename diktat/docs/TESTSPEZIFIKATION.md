# Testspezifikation Diktat

**Gilt für:** Diktat ab Version 0.9.1 · **Stand:** 28.12.2026 · **Zielgruppe:** Pilotnutzende und IT

Diese Spezifikation beschreibt, *was* im Pilot getestet wird, *wie* und *woran* man ein gutes Ergebnis erkennt. Sie ist so geschrieben, dass man sie ohne technische Vorkenntnisse abarbeiten kann. Abkürzungen erklärt das [Glossar](GLOSSAR.md).

**Zum Ausfüllen** gibt es die Tabelle [Testprotokoll.xlsx](Testprotokoll.xlsx). Sie enthält dieselben Testfälle mit Spalten für Ergebnis und Bemerkung, dazu Blätter für den Steckbrief, den Standardtext und den Fragebogen. Sie lässt sich mit LibreOffice Calc oder Excel öffnen.

## 1. Ziel des Pilots

Der Pilot soll drei Fragen beantworten:

1. **Hilft Diktat im Arbeitsalltag?** Ist man mit Diktat samt Korrigieren schneller oder weniger belastet als mit der Tastatur?
2. **Funktioniert es in unserer Umgebung?** Läuft es in LibreOffice, in Citrix (Workspace App und Browser) und unter den Sicherheitsvorgaben des Hauses?
3. **Lässt es sich verantwortbar betreiben?** Lassen sich die Zusagen zu Datenschutz und Sicherheit nachprüfen, und kann die IT es zentral bereitstellen?

Nicht Ziel des Pilots: die Bedienung des ganzen PCs per Sprache und der Server-Modus. Letzterer wird erst getestet, wenn ein Server bereitsteht.

## 2. Wer testet was

| Kürzel | Rolle | Aufgaben |
|---|---|---|
| **P** | Pilotnutzende | Bedienung, Erkennung, Einfügen, Alltagstest, Fragebogen |
| **IT** | Systembetreuung | Bereitstellung, Sicherheitsprüfungen, Citrix/eLux, Unterstützung der Pilotnutzenden |

Tests mit **P** kann die Pilotperson allein durchführen. Wenn das wegen einer Beeinträchtigung mühsam ist, darf eine zweite Person die Bedienung des Protokolls übernehmen; die Bewertung trifft die Pilotperson.

## 3. Vorbereitung

**Für alle:**
- [ ] Diktat ist entpackt und gestartet (Test A02), das Modell ist vorhanden (A03).
- [ ] Ein gutes **Headset** ist angeschlossen. Ein Headset nah am Mund verbessert die Erkennung mehr als jede Einstellung.
- [ ] LibreOffice Writer ist geöffnet, ein leeres Dokument liegt bereit.
- [ ] Zugang zur Citrix-Sitzung ist vorhanden (Workspace App und, wenn vorgesehen, Browser).
- [ ] Das Testprotokoll ist geöffnet; das Blatt **Steckbrief** ist ausgefüllt.
- [ ] **Keine echten personenbezogenen oder vertraulichen Daten** diktieren. Für Tests eigene, erfundene Texte oder den Standardtext verwenden.

**Für die IT zusätzlich:**
- [ ] Testbenutzer ohne lokale Adminrechte.
- [ ] Netzfreigabe für die Modellquelle (Test K01) und für die gemeinsamen Listen (K05).
- [ ] Bewertung durch den Virenscanner liegt vor oder läuft (J05).

**Empfohlene Reihenfolge:** A → B → E01–E05 → C01 → D → F → G → H → I → C02–C08 → E06–E09, danach der Alltagstest M. IT-Blöcke J, K, L parallel. Die Muss-Tests der Blöcke A, B, D und E01–E05 zuerst, denn ohne sie lohnen die übrigen nicht.

Zeitbedarf ungefähr: Muss-Tests der Pilotperson 1,5–2 Stunden, alle P-Tests einen halben Tag, IT-Blöcke einen halben bis ganzen Tag, plus mindestens zwei Wochen Alltagstest.

## 4. Bewertung

**Ergebnis je Testfall**

| Ergebnis | Bedeutung |
|---|---|
| **OK** | Das erwartete Ergebnis ist eingetreten. |
| **Teilweise** | Grundsätzlich ja, aber mit Einschränkung (in der Bemerkung beschreiben). |
| **Fehler** | Das erwartete Ergebnis ist nicht eingetreten. Bitte eine Fehlermeldung nach Abschnitt 8 schreiben. |
| **Nicht getestet** | Nicht möglich oder nicht relevant (Grund in der Bemerkung). |

**Schwere eines Fehlers**

| Schwere | Bedeutung | Beispiel |
|---|---|---|
| **A – blockiert** | Diktat ist für die Aufgabe nicht nutzbar. | Text kommt in Citrix gar nicht an. |
| **B – stört** | Es geht, aber umständlich oder unzuverlässig. | Umlaute fehlen gelegentlich. |
| **C – Schönheit** | Kleinigkeit ohne Einfluss auf die Arbeit. | Ein Text in der Oberfläche ist abgeschnitten. |

**Priorität der Testfälle:** *Muss* = entscheidend für eine Weiterführung. *Soll* = wichtig für den Alltag. *Kann* = hilfreich, aber nicht entscheidend.

## 5. Testfälle

Jeder Testfall nennt in der Spalte *Warum*, was er absichern soll. Wer weiß, worauf es ankommt, kann ungewöhnliche Beobachtungen besser einordnen und auch Dinge melden, die nicht im erwarteten Ergebnis stehen.

### A – Installation und erster Start

Ziel: Die App lässt sich ohne Adminrechte einrichten und findet ihr Modell.

| ID | Wer | Prio | Test | So geht's | Erwartetes Ergebnis |
|---|---|---|---|---|---|
| A01 | IT | Muss | **Programmordner prüfen**<br>*Warum:* Sicherstellen, dass die ausgelieferte Version unverändert ist. | ZIP entpacken. In PowerShell `Get-FileHash .\Diktat\Diktat.exe` ausführen und mit der mitgelieferten Prüfsumme vergleichen. | Prüfsumme stimmt überein. |
| A02 | P | Muss | **Erster Start ohne Adminrechte**<br>*Warum:* Die App soll ohne Installation und ohne Adminrechte laufen. | `Diktat.exe` mit normalem Benutzerkonto per Doppelklick starten. | Fenster öffnet sich ohne Rückfrage nach Adminrechten. Ein Mikrofon-Symbol erscheint am unteren Bildschirmrand, ein Symbol im Infobereich der Taskleiste. |
| A03 | P | Muss | **Modell bereitstellen**<br>*Warum:* Ohne Modell keine Erkennung; der Weg dorthin muss klappen. | Einstellungen → Spracherkennung → „Parakeet-Modell herunterladen“ (oder das von der IT bereitgestellte Modell verwenden). | Nach Download und Entpacken steht oben „🎤 Bereit“. Unter Spracherkennung steht „✔ Parakeet-Modell vorhanden“. |
| A04 | P | Muss | **Mikrofon wählen**<br>*Warum:* Am Arbeitsplatz gibt es oft mehrere Geräte (Headset, Webcam, Notebook). | Einstellungen → Mikrofon → Gerät: das Headset wählen. „Speichern & übernehmen“. | Beim Sprechen bewegt sich der Pegelbalken am Mikrofon-Symbol. |
| A05 | P | Soll | **Zweiter Start**<br>*Warum:* Doppelte Instanzen würden das Tastenkürzel blockieren. | Während Diktat läuft, `Diktat.exe` noch einmal starten. | Es startet keine zweite App; das vorhandene Fenster kommt nach vorn. |
| A06 | P | Soll | **Autostart**<br>*Warum:* Für den Alltag soll Diktat nach der Anmeldung bereitstehen. | „Mit Windows starten“ anhaken, abmelden, wieder anmelden. | Diktat startet ohne Fenster nur mit Symbol im Infobereich und dem Mikrofon-Symbol und ist bereit. |

### B – Bedienung

Ziel: Starten und Stoppen funktioniert zuverlässig auf allen vorgesehenen Wegen.

| ID | Wer | Prio | Test | So geht's | Erwartetes Ergebnis |
|---|---|---|---|---|---|
| B01 | P | Muss | **Kurz drücken = an/aus**<br>*Warum:* Hauptbedienweg für längeres Diktieren. | In LibreOffice Writer den Cursor setzen. Pause-Taste (bzw. das gewählte Kürzel) kurz drücken, einen Satz sprechen, kurz warten, Taste erneut kurz drücken. | Start- und Endton. Symbol rot während der Aufnahme, danach blau. Der Satz steht im Dokument. |
| B02 | P | Muss | **Halten = sprechen**<br>*Warum:* Für kurze Einwürfe ohne zweiten Tastendruck. | Taste gedrückt halten, einen Satz sprechen, loslassen. | Aufnahme läuft nur, solange die Taste gedrückt ist. Der Satz erscheint kurz nach dem Loslassen. |
| B03 | P | Muss | **Klick auf das Mikrofon-Symbol**<br>*Warum:* Bedienweg ohne Tastatur, und Ausweg, wenn Citrix das Kürzel abfängt. | In Writer klicken, dann auf das Mikrofon-Symbol klicken, sprechen, erneut klicken. | Text landet in Writer (nicht im Diktat-Fenster). Der Cursor in Writer bleibt erhalten. |
| B04 | P | Soll | **Eigenes Tastenkürzel**<br>*Warum:* Jede Person soll das Kürzel wählen können, das zu ihr passt, z. B. ein Fußschalter. | Einstellungen → Bedienung → „Neue Taste drücken …“, gewünschte Taste oder Kombination drücken, speichern. Damit B01 wiederholen. | Das neue Kürzel funktioniert; das alte nicht mehr. |
| B05 | P | Soll | **Modus Halten bzw. Umschalten**<br>*Warum:* Manche Menschen können eine Taste nicht halten, andere wollen kein Umschalten. | Verhalten auf „Umschalten“ stellen, B02 versuchen. Dann auf „Halten“ stellen, B01 versuchen. | Im Modus Umschalten startet ein Druck und ein zweiter stoppt; im Modus Halten zählt nur das Halten. |
| B06 | P | Soll | **Symbol verschieben**<br>*Warum:* Das Symbol darf keine Arbeitsfläche verdecken. | Mikrofon-Symbol mit gedrückter Maustaste an eine andere Stelle ziehen. App beenden und neu starten. | Symbol bleibt an der neuen Stelle, auch nach dem Neustart. |
| B07 | P | Kann | **Bedienung über den Infobereich**<br>*Warum:* Zusätzlicher Weg, falls Symbol ausgeblendet ist. | Rechtsklick auf das Symbol im Infobereich → „Diktat starten“. | Diktat startet; der Menüpunkt heißt danach „Diktat beenden“. |

### C – Erkennungsqualität

Ziel: Der Text ist so gut, dass Nacharbeiten weniger Zeit kostet als Tippen. Gemessen wird mit dem Standardtext aus Abschnitt 9.

| ID | Wer | Prio | Test | So geht's | Erwartetes Ergebnis |
|---|---|---|---|---|---|
| C01 | P | Muss | **Standardtext vorlesen**<br>*Warum:* Ein immer gleicher Text macht Ergebnisse vergleichbar: zwischen Personen, Mikrofonen, Versionen. | Den Standardtext (Abschnitt 9) in normalem Tempo in ein leeres Writer-Dokument diktieren. Danach Fehler zählen (Anleitung Abschnitt 9). | Höchstens 5 Fehler je 100 Wörter (Ziel). Ergebnis und Mikrofon im Protokoll notieren. |
| C02 | P | Muss | **Eigene Alltagstexte**<br>*Warum:* Der Standardtext enthält nicht die eigene Fachsprache. | Drei typische Texte aus dem eigenen Arbeitsalltag diktieren (ohne echte personenbezogene Daten). | Text ist brauchbar. Häufige Fehler als „gesagt → erkannt“ notieren; daraus werden Ersetzungen. |
| C03 | P | Muss | **Zahlen, Daten, Uhrzeiten, Beträge**<br>*Warum:* Gerade diese Angaben müssen stimmen und sind für Erkennung schwierig. | Diktieren: „Am 3. März 2027 um 14:30 Uhr, Aktenzeichen 12 345, Betrag 1.250,50 Euro.“ | Zahlen sind korrekt; Schreibweise (Ziffern/Wörter) notieren. |
| C04 | P | Soll | **Leise sprechen**<br>*Warum:* Manche Menschen sprechen leise oder mit wenig Kraft. | Einen Absatz deutlich leiser als normal diktieren. Falls schlecht: Empfindlichkeit auf 4–5 und ggf. Verstärkung erhöhen, wiederholen. | Mit angepasster Einstellung wird der Text vollständig erkannt. |
| C05 | P | Soll | **Störgeräusche**<br>*Warum:* Im Büro telefonieren Kolleginnen, Tastaturen klappern. | Einen Absatz diktieren, während im Raum gesprochen wird oder Radio läuft. | Fremde Gespräche erscheinen nicht oder kaum als Text. Falls doch: Empfindlichkeit senken und notieren. |
| C06 | P | Soll | **Stille ohne Text**<br>*Warum:* Bei Pausen darf kein erfundener Text erscheinen. | Diktat starten, 30 Sekunden nichts sagen, stoppen. | Es erscheint kein Text. |
| C07 | P | Kann | **Englische Fachbegriffe**<br>*Warum:* Dienstliche Texte enthalten oft englische Begriffe. | „Das Update für den Workspace-Client kommt per Software Center.“ | Begriffe erkannt; Schreibweise notieren. |
| C08 | P | Kann | **Vergleich Whisper**<br>*Warum:* Prüfen, ob Whisper für die eigene Fachsprache besser ist. | Einstellungen → Spracherkennung → Whisper (Modell small). C01 wiederholen. | Fehlerzahl und Wartezeit im Protokoll notieren. Erwartung: deutlich langsamer. |

### D – Tempo und Fließtext

Ziel: Der Text kommt zügig und vollständig, auch bei langem, flüssigem Sprechen. (Hier lag der Fehler im ersten Pilot.)

| ID | Wer | Prio | Test | So geht's | Erwartetes Ergebnis |
|---|---|---|---|---|---|
| D01 | P | Muss | **Wartezeit je Satz**<br>*Warum:* Zu lange Wartezeit unterbricht den Gedankenfluss. | Einen Satz sprechen, kurze Pause, und schätzen, wie lange es bis zum Erscheinen dauert. | Mit Parakeet höchstens etwa 2 Sekunden nach Satzende. |
| D02 | P | Muss | **Flüssig ohne Pausen**<br>*Warum:* Bei flüssigem Sprechen kam im ersten Pilot lange kein Text. | Eine Minute ohne bewusste Pausen sprechen (z. B. einen Zeitungsartikel vorlesen). | Text erscheint fortlaufend, etwa alle 5 Sekunden, nicht erst am Ende. Der Balken am Symbol leuchtet beim Sprechen hell. |
| D03 | P | Muss | **5 Minuten am Stück**<br>*Warum:* Längere Diktate dürfen nichts verlieren. | Fünf Minuten zusammenhängend diktieren. | Kein Satz fehlt, Reihenfolge stimmt, App bleibt bedienbar. |
| D04 | P | Soll | **Rechner bleibt bedienbar**<br>*Warum:* Die Erkennung darf andere Arbeit nicht ausbremsen. | Während des Diktats in einem anderen Programm scrollen oder eine Datei öffnen. | Keine spürbaren Hänger. |

### E – Einfügen in Programme

Ziel: Der Text kommt überall richtig an, wo er gebraucht wird, mit allen Sonderzeichen.

| ID | Wer | Prio | Test | So geht's | Erwartetes Ergebnis |
|---|---|---|---|---|---|
| E01 | P | Muss | **Testtext LibreOffice lokal**<br>*Warum:* Prüft Umlaute, ß, € und Anführungszeichen ohne Sprechen. | Diktat-Fenster → „Testtext in 3 Sekunden einfügen“, sofort in Writer klicken. | Genau: `Test: äöü ÄÖÜ ß € – „Anführung“ 123` |
| E02 | P | Muss | **LibreOffice Writer lokal diktieren**<br>*Warum:* Hauptanwendung. | Zwei Absätze diktieren, mit „neuer Absatz“ dazwischen. | Text korrekt, Absatz an der richtigen Stelle. Autokorrektur von LibreOffice stört nicht. |
| E03 | P | Soll | **LibreOffice Calc**<br>*Warum:* Eingaben in Tabellenzellen. | In eine Zelle klicken, ein Wort diktieren, „Eingabe“ sagen. | Wort steht in der Zelle; der Cursor springt in die nächste Zeile. |
| E04 | P | Muss | **Citrix Workspace App**<br>*Warum:* Zweite Hauptanwendung. | In der Citrix-Sitzung LibreOffice öffnen. Testtext (E01) und ein Diktat wiederholen. | Testtext exakt; Diktat vollständig. Bei Fehlern: Profil `wfica32` Verzögerung erhöhen (Abschnitt 7). |
| E05 | P | Muss | **Citrix im Browser**<br>*Warum:* Zugang ohne Workspace App. | Citrix über den Browser öffnen. E01 und ein Diktat wiederholen. | Wie E04. Bei Fehlern Browser-Profil anlegen, z. B. `msedge \| Tippen \| 5`. |
| E06 | P | Soll | **Citrix im Vollbild**<br>*Warum:* Im Vollbild fängt Citrix Tastenkürzel ab. | Citrix-Fenster auf Vollbild, dann B01 und B03 versuchen. | Mindestens einer der Wege funktioniert. Notieren, welcher. |
| E07 | P | Soll | **Browser-Formular und E-Mail**<br>*Warum:* Typische weitere Eingabefelder. | In ein Textfeld einer Webseite und in eine neue E-Mail diktieren. | Text kommt korrekt an. |
| E08 | P | Soll | **Modus Zwischenablage**<br>*Warum:* Alternative bei Problemen mit Tippen. | Etwas Eigenes in die Zwischenablage kopieren. Einstellungen → „Einfügen über Zwischenablage“. Einen Satz diktieren, danach Strg+V in einem leeren Dokument. | Diktat erscheint korrekt; danach fügt Strg+V wieder den eigenen, vorher kopierten Inhalt ein. |
| E09 | P | Soll | **Fensterwechsel während des Diktats**<br>*Warum:* Text darf nicht im falschen Fenster landen. | Diktat starten, Satz sprechen, sofort in ein anderes Fenster klicken. | Text landet im Fenster, das beim Einfügen aktiv ist. Verhalten notieren und bewerten, ob das so passt. |

### F – Sprachbefehle

Ziel: Befehle wirken, wenn sie allein gesagt werden, und nur dann.

| ID | Wer | Prio | Test | So geht's | Erwartetes Ergebnis |
|---|---|---|---|---|---|
| F01 | P | Muss | **neuer Absatz / neue Zeile**<br>*Warum:* Häufigster Befehl. | „Erster Satz. Neuer Absatz. Zweiter Satz. Neue Zeile. Dritter Satz.“ | Absatz und Zeilenumbruch an den richtigen Stellen; die Befehlswörter stehen nicht im Text. |
| F02 | P | Muss | **lösch das**<br>*Warum:* Schnelle Korrektur. | Einen Satz diktieren, Pause, „lösch das“. | Der zuletzt eingefügte Satz verschwindet, sonst nichts. |
| F03 | P | Soll | **rückgängig / wiederherstellen**<br>*Warum:* Rückgriff auf die Funktionen des Programms. | „rückgängig“, dann „wiederherstellen“. | Wirkt wie Strg+Z bzw. Strg+Y. |
| F04 | P | Soll | **Markieren, kopieren, einfügen, speichern**<br>*Warum:* Bedienung ohne Hände. | Nacheinander „alles markieren“, „kopieren“, in ein neues Dokument wechseln, „einfügen“, „speichern“. | Jeder Befehl wirkt wie die zugehörige Tastenkombination. |
| F05 | P | Soll | **Tabulator, Eingabe, Rücktaste, Wort löschen**<br>*Warum:* Feinkorrektur und Formulare. | Jeden Befehl einzeln sagen. | Entsprechende Taste wirkt. |
| F06 | P | Muss | **Kein Befehl mitten im Satz**<br>*Warum:* „einfügen“ im Satz darf kein Strg+V auslösen. | „Bitte die Anlage einfügen und speichern.“ | Der Satz erscheint als Text; nichts wird eingefügt oder gespeichert. |
| F07 | P | Soll | **Diktat beenden**<br>*Warum:* Stopp ohne Taste. | „Diktat beenden“ sagen. | Aufnahme stoppt. |
| F08 | P | Kann | **Satzzeichen ansagen**<br>*Warum:* Für Personen, die Zeichensetzung selbst bestimmen wollen. | Einstellung „Satzzeichen ansagen“ ein. „Hallo Komma wie geht es dir Fragezeichen“. | „Hallo, wie geht es dir?“ |

### G – Bausteine, Ersetzungen, Wörterbuch, Verlauf

Ziel: Wiederkehrendes und Fachbegriffe lassen sich selbst einrichten.

| ID | Wer | Prio | Test | So geht's | Erwartetes Ergebnis |
|---|---|---|---|---|---|
| G01 | P | Muss | **Baustein einfügen**<br>*Warum:* Spart Zeit bei Standardtexten. | „Baustein Grußformel“, danach „Baustein Datum“. | „Mit freundlichen Grüßen“ und das heutige Datum erscheinen. |
| G02 | P | Soll | **Eigener Baustein**<br>*Warum:* Jede Person hat eigene Standardtexte. | Reiter Wörterbuch & Bausteine → Textbausteine: `Rückruf => Ich rufe Sie heute bis {uhrzeit} zurück.` Speichern und „Baustein Rückruf“ sagen. | Text mit aktueller Uhrzeit erscheint. |
| G03 | P | Muss | **Ersetzung**<br>*Warum:* Korrigiert Fachbegriffe, die immer gleich falsch erkannt werden. | Ersetzungen: einen in C02 notierten Fehler eintragen, z. B. `S G B neun => SGB IX`. Speichern, Begriff diktieren. | Der Begriff erscheint richtig. |
| G04 | P | Soll | **Verlauf**<br>*Warum:* Zuletzt erkannte Texte sollen erneut nutzbar sein. | Im Reiter Diktat den Verlauf ansehen, einen Eintrag erneut einfügen. | Eintrag erscheint im Zielprogramm. Nach Beenden der App ist der Verlauf leer. |
| G05 | P | Kann | **Wörterbuch (nur Whisper)**<br>*Warum:* Whisper kann Fachbegriffe vorab kennen. | Mit Whisper: Begriff ins Wörterbuch, diktieren. | Schreibweise verbessert sich. |

### H – Anzeige und Barrierefreiheit

Ziel: Die App passt sich an die Bedürfnisse der Person an.

| ID | Wer | Prio | Test | So geht's | Erwartetes Ergebnis |
|---|---|---|---|---|---|
| H01 | P | Muss | **Größe des Fensters**<br>*Warum:* Große Schrift für Menschen mit Sehbeeinträchtigung. | Einstellungen → Anzeige & Start → „Größe dieses Fensters“ auf das Maximum. | Alles wird größer, nichts wird abgeschnitten. |
| H02 | P | Muss | **Größe des Mikrofon-Symbols**<br>*Warum:* Zustand muss aus dem Augenwinkel erkennbar sein. | „Größe Mikrofon-Symbol“ verändern. | Symbol wird größer bzw. kleiner, Zustandsfarben bleiben gut unterscheidbar. |
| H03 | P | Soll | **Töne**<br>*Warum:* Rückmeldung ohne Hinsehen. | „Töne bei Start und Ende“ ein- und ausschalten. | Töne entsprechend hörbar bzw. still. |
| H04 | P | Soll | **Bedienung des Fensters per Tastatur**<br>*Warum:* Nicht jede Person kann eine Maus bedienen. | Im Diktat-Fenster nur mit Tab, Umschalt+Tab, Leertaste und Pfeiltasten Einstellungen ändern und speichern. | Alle Elemente erreichbar; der Fokus ist sichtbar. |
| H05 | P | Kann | **Bildschirmleser**<br>*Warum:* Falls am Arbeitsplatz ein Bildschirmleser (z. B. NVDA) genutzt wird. | Mit Bildschirmleser durch das Fenster navigieren. | Beschriftungen werden vorgelesen. Probleme notieren. |
| H06 | P | Soll | **Farben und Zustände**<br>*Warum:* Rot/Grün-Schwäche u. Ä. | Zustände bereit / hört zu / verarbeitet beobachten. | Zustand ist auch ohne Farbe erkennbar (Symbol/Text). Wenn nicht: notieren. |

### I – Robustheit

Ziel: Störungen im Alltag führen nicht zu Absturz, Datenverlust oder hängenbleibendem Mikrofon.

| ID | Wer | Prio | Test | So geht's | Erwartetes Ergebnis |
|---|---|---|---|---|---|
| I01 | P | Muss | **Headset abziehen**<br>*Warum:* Kommt im Alltag vor. | Während des Diktats das Headset abziehen, später wieder anstecken und neu starten. | Verständliche Meldung, kein Absturz. Nach erneutem Start funktioniert es wieder (ggf. Gerät neu wählen). |
| I02 | P | Muss | **Bildschirm sperren**<br>*Warum:* Die Aufnahme darf nicht unbemerkt weiterlaufen. | Während des Diktats Win+L drücken, wieder anmelden. | Verhalten notieren: Läuft die Aufnahme weiter? Erwartung: Nach dem Entsperren ist klar erkennbar, ob aufgenommen wird. |
| I03 | P | Soll | **Ruhezustand**<br>*Warum:* Laptop zuklappen, Standby. | Rechner in den Energiesparmodus und zurück. | Diktat funktioniert danach ohne Neustart oder meldet klar, was zu tun ist. |
| I04 | P | Soll | **Ganzer Arbeitstag**<br>*Warum:* Speicherlecks und Hänger zeigen sich erst nach Stunden. | Diktat einen ganzen Tag laufen lassen und immer wieder nutzen. | Keine Verlangsamung, kein Absturz. Im Task-Manager am Abend Arbeitsspeicher notieren (erwartet: etwa 1 GB mit Parakeet). |
| I05 | P | Soll | **Belegtes Tastenkürzel**<br>*Warum:* Ein anderes Programm kann dasselbe Kürzel nutzen. | Als Kürzel eine Kombination wählen, die ein anderes laufendes Programm schon nutzt (z. B. das Kürzel eines Screenshot-Werkzeugs). | Klare Meldung „Tastenkürzel ist bereits belegt“. |

### J – Datenschutz und Sicherheit (IT)

Ziel: Die Zusagen aus VERFAHREN.md lassen sich nachprüfen.

| ID | Wer | Prio | Test | So geht's | Erwartetes Ergebnis |
|---|---|---|---|---|---|
| J01 | IT | Muss | **Keine Netzwerkverbindung**<br>*Warum:* Kernaussage für Datenschutz: Audio verlässt den Rechner nicht. | Ressourcenmonitor → Netzwerk, nach `Diktat.exe` filtern. 2 Minuten diktieren. Alternativ ausgehende Firewall-Regel für `Diktat.exe` setzen und diktieren. | Keine Verbindung während des Diktats; mit Firewall-Sperre funktioniert das Diktat weiter. |
| J02 | IT | Muss | **Keine Audiodateien**<br>*Warum:* Aufnahmen dürfen nicht gespeichert werden. | Nach einem Diktat `%APPDATA%\Diktat`, `%LOCALAPPDATA%\Diktat` und `%TEMP%` nach neuen `.wav`/`.mp3`-Dateien durchsuchen. | Keine Audiodateien. |
| J03 | IT | Muss | **Protokoll ohne Inhalte**<br>*Warum:* Das Protokoll muss ohne Bedenken an den Support gehen können. | Einen Satz mit einem markanten Wort diktieren. `protokoll.log` öffnen und nach dem Wort suchen. | Wort steht nicht im Protokoll (Einstellung „Diktierte Texte ins Protokoll schreiben“ aus). |
| J04 | IT | Muss | **Kein Mitlesen der Tastatur**<br>*Warum:* Diktat darf kein Keylogger sein. | Im Quellcode nach `SetWindowsHookEx` suchen (z. B. `findstr /s SetWindowsHookEx src\*.cs`) und `RegisterHotKey` in `src/Win32.cs` ansehen. | Kein Treffer für `SetWindowsHookEx`; nur `RegisterHotKey` für das gewählte Kürzel. |
| J05 | IT | Muss | **Virenscanner**<br>*Warum:* Muss vor der Verteilung geklärt sein. | Programmordner mit dem Haus-Scanner prüfen. Bei Fund: Fundname, betroffene Datei, Prüfsumme notieren. | Kein Fund oder dokumentierte Bewertung als Fehlalarm durch die IT-Sicherheit. |
| J06 | IT | Soll | **Rechte**<br>*Warum:* Die App soll mit Standardrechten auskommen. | Unter einem Standardkonto ohne lokale Adminrechte alle Muss-Tests aus A und B wiederholen. | Alles funktioniert. |

### K – Zentrale Bereitstellung (IT)

Ziel: Die IT kann Diktat für viele Arbeitsplätze einheitlich bereitstellen.

| ID | Wer | Prio | Test | So geht's | Erwartetes Ergebnis |
|---|---|---|---|---|---|
| K01 | IT | Muss | **Interne Modellquelle**<br>*Warum:* Unabhängigkeit von Internetquellen. | Modellordner auf eine Freigabe legen, in `diktat-standard.json` `ModelSource` setzen, bei einem Benutzer ohne Modell „Parakeet-Modell herunterladen“. | Modell wird von der Freigabe geholt; kein Internetzugriff. |
| K02 | IT | Muss | **Beschädigte Modelldatei**<br>*Warum:* Prüfsummenkontrolle muss greifen. | Auf einer Testfreigabe eine Modelldatei abschneiden oder verändern, dann K01 wiederholen. | Meldung „Prüfsumme … stimmt nicht“; nichts wird übernommen. |
| K03 | IT | Soll | **Modell im Programmordner**<br>*Warum:* Variante ganz ohne Download. | Modellordner nach `<Programmordner>\modelle\` legen, Benutzer ohne Modell anmelden. | Diktat ist sofort bereit. |
| K04 | IT | Soll | **Vorgaben**<br>*Warum:* Einheitlicher Start für neue Benutzer. | `diktat-standard.json` neben die Exe legen, bei einem neuen Benutzer starten. | Einstellungen entsprechen den Vorgaben; der Benutzer kann sie ändern. |
| K05 | IT | Soll | **Gemeinsame Listen**<br>*Warum:* Fachbegriffe und Bausteine zentral pflegen. | `diktat-gemeinsam.json` mit einer Ersetzung und einem Baustein auf einer Freigabe (Leserecht für Benutzer), `SharedFile` setzen, starten. | Ersetzung und Baustein wirken; der Benutzer kann sie nicht ändern, aber eigene ergänzen. |
| K06 | IT | Soll | **Roaming-Profil**<br>*Warum:* Einstellungen sollen dem Benutzer folgen. | Einstellungen ändern, an einem anderen Rechner anmelden. | Einstellungen sind dort vorhanden (das Modell muss dort bereitstehen). |
| K07 | IT | Kann | **Softwareverteilung**<br>*Warum:* Ausrollen über das hauseigene Werkzeug. | Ordner per Softwareverteilung ausrollen, Verknüpfung im Startmenü anlegen. | Benutzer kann Diktat ohne weitere Schritte starten. |

### L – Citrix-Sitzung und eLux (IT, sofern verfügbar)

Ziel: Klären, ob Diktat in der Sitzung tragfähig läuft. Voraussetzung für Thin Clients.

| ID | Wer | Prio | Test | So geht's | Erwartetes Ergebnis |
|---|---|---|---|---|---|
| L01 | IT | Soll | **Mikrofon in der Sitzung**<br>*Warum:* Ohne Audioumleitung kein Diktat auf eLux. | Diktat auf dem VDA bereitstellen. Vom eLux-Client aus anmelden, Diktat starten, sprechen. | Pegelbalken bewegt sich; Text erscheint. |
| L02 | IT | Soll | **Rechenlast**<br>*Warum:* Viele Sitzungen teilen sich die CPU. | Während eines Diktats CPU-Last des VDA beobachten; wenn möglich mit 2–3 gleichzeitig Diktierenden. | Wartezeit je Satz und CPU-Spitzen notieren. Grundlage für die Entscheidung über den Server-Modus. |
| L03 | IT | Soll | **Arbeitsspeicher je Sitzung**<br>*Warum:* Sitzungsdichte des VDA einplanen. | Arbeitsspeicher von `Diktat.exe` in der Sitzung notieren. | Wert notiert (erwartet etwa 1 GB). |

### M – Alltagstest

Ziel: Klären, ob Diktat im echten Arbeitsalltag hilft. Dauer: mindestens 2 Wochen.

| ID | Wer | Prio | Test | So geht's | Erwartetes Ergebnis |
|---|---|---|---|---|---|
| M01 | P | Muss | **Nutzung im Alltag**<br>*Warum:* Kurze Tests zeigen nicht, ob das Werkzeug auf Dauer trägt. | Zwei Wochen lang für alle geeigneten Texte nutzen. Probleme sofort mit Datum notieren (Vorlage Abschnitt 8). | Fragebogen (Abschnitt 6) am Ende ausgefüllt. |

## 6. Fragebogen zum Abschluss

Nach dem Alltagstest von der Pilotperson auszufüllen (Blatt **Fragebogen** im Testprotokoll). Bewertung jeweils von 1 (trifft gar nicht zu) bis 5 (trifft voll zu), dazu gern eine Bemerkung.

1. Diktat erleichtert mir die Arbeit spürbar.
2. Mit Diktat bin ich insgesamt schneller als mit der Tastatur (inklusive Korrigieren).
3. Die Erkennung ist für meine Texte gut genug.
4. Der Text erscheint schnell genug.
5. Das Starten und Stoppen ist für mich einfach.
6. Ich sehe bzw. höre jederzeit, ob Diktat zuhört.
7. Das Einfügen in LibreOffice klappt zuverlässig.
8. Das Einfügen in Citrix klappt zuverlässig.
9. Ich kann die Einstellungen an meine Bedürfnisse anpassen.
10. Ich möchte Diktat nach dem Pilot weiter nutzen.
11. Ich würde Diktat Kolleginnen und Kollegen empfehlen.

Zusätzlich offen:
- Was hat am meisten geholfen?
- Was hat am meisten gestört?
- Welche Funktion fehlt am dringendsten?

## 7. Häufige Abhilfen während des Tests

| Beobachtung | Was ausprobieren | Warum das hilft |
|---|---|---|
| Kein Text, Balken bewegt sich nicht | Einstellungen → Mikrofon → richtiges Gerät wählen. In Windows prüfen: *Einstellungen → Datenschutz → Mikrofon → Desktop-Apps* erlaubt. | Die App hört auf ein anderes Gerät, oder Windows sperrt den Zugriff. |
| Balken bewegt sich, leuchtet aber beim Sprechen nicht hell | Empfindlichkeit erhöhen (4 oder 5), ggf. Verstärkung erhöhen. | Die Pausenerkennung hält die Stimme für zu leise und damit für Rauschen. |
| Raumgeräusche werden zu Text | Empfindlichkeit senken (1 oder 2). | Dann gilt nur deutliche, nahe Sprache als Sprache. |
| Umlaute oder Zeichen fehlen in Citrix | Einstellungen → Einfügen in Programme: für `wfica32` (bzw. den Browser) die Verzögerung auf 5–10 ms erhöhen, oder „Einfügen“ statt „Tippen“. | Die Zeichen werden über das Netz in die Sitzung übertragen; zu schnell gesendet, gehen einzelne verloren. |
| Tastenkürzel wirkt in Citrix nicht | Einfache Taste (Pause, F13) nehmen oder das Mikrofon-Symbol anklicken. | Im Vollbild leitet Citrix Tastenkombinationen in die Sitzung weiter, die App bekommt sie dann nicht mehr. |
| Satzanfänge klein geschrieben | „Pause bis Text erscheint“ etwas erhöhen (z. B. 1,5 s). | Längere Abschnitte geben der Erkennung mehr Satzzusammenhang. |
| Fachbegriff immer gleich falsch | Ersetzung anlegen (Test G03). | Parakeet kennt keine eigenen Wörterbücher, die Ersetzung korrigiert danach. |

## 8. Fehlermeldung schreiben

Eine gute Fehlermeldung spart Rückfragen. Bitte möglichst diese Punkte (Vorlage zum Kopieren):

```
Testfall:        (z. B. E04)
Datum, Uhrzeit:
Diktat-Version:  (Befehle & Hilfe → Über)
Programm:        (z. B. LibreOffice in Citrix Workspace, Vollbild)
Was ich gemacht habe:
  1.
  2.
Was ich erwartet habe:
Was passiert ist:
Wie oft:         (immer / manchmal / einmal)
Schwere:         (A / B / C)
Beispiel:        gesagt „…“  →  erkannt „…“   (ohne echte Daten)
Protokoll:       (Einstellungen → Protokoll öffnen; die Zeilen zur Uhrzeit anhängen)
```

*Warum das Protokoll:* Es enthält Zeitpunkte, Erkennungsdauer, Zahl der Abschnitte je Aufnahme und Fehlermeldungen, aber **keine diktierten Texte**. Es kann deshalb ohne Bedenken weitergegeben werden. *Warum die Uhrzeit:* Damit lassen sich die passenden Zeilen im Protokoll finden.

Bei Fehlern der Schwere **A** bitte nicht bis zum Testende warten, sondern sofort melden.

## 9. Standardtext und Fehlerzählung

**Warum ein fester Text:** Nur mit immer demselben Text lassen sich Ergebnisse vergleichen, etwa zwischen zwei Mikrofonen, zwei Einstellungen oder zwei Programmversionen. Der Text enthält typische Stolpersteine: Zahlen, Daten, Uhrzeiten, Beträge, Umlaute, Abkürzungen, Fachbegriffe aus dem Inklusionsbereich.

**So geht's:** In normalem Tempo und normaler Lautstärke vorlesen, wie man auch sonst diktieren würde. Satzzeichen nicht ansagen. Keine Wiederholungen, auch nicht bei Versprechern.

> Sehr geehrte Damen und Herren, vielen Dank für Ihr Schreiben vom 14. Februar. Wir haben Ihren Antrag geprüft und können Ihnen Folgendes mitteilen: Die beantragte Arbeitsplatzausstattung wird für zwölf Monate bewilligt. Die Kosten in Höhe von 2.480 Euro übernimmt das Integrationsamt zu 80 Prozent. Bitte reichen Sie die Rechnung bis spätestens 30. Juni ein. Für Rückfragen erreichen Sie uns montags bis donnerstags zwischen 9 und 15 Uhr. Außerdem weisen wir darauf hin, dass die Schwerbehindertenvertretung über die Maßnahme informiert wurde. Ein Gespräch zur Überprüfung ist für Mittwoch, den 3. September, um 10:30 Uhr in Raum 2.17 vorgesehen. Bringen Sie dazu bitte Ihre Unterlagen und das Formular B 12 mit. Mit freundlichen Grüßen

Der Text hat **112 Wörter**.

**Fehler zählen:** Den erkannten Text Wort für Wort mit dem Original vergleichen und zählen:
- **falsche** Wörter (anderes Wort, falsche Zahl, falsche Schreibweise, die den Sinn ändert),
- **fehlende** Wörter,
- **überzählige** Wörter.

Nicht als Fehler zählen: Groß- und Kleinschreibung, Satzzeichen, Zahl als Wort statt Ziffer („zwölf“ statt „12“ und umgekehrt), solange der Sinn stimmt. *Warum:* Diese Dinge sind schnell korrigiert oder Geschmackssache; gezählt wird, was beim Lesen stört oder den Inhalt verfälscht.

**Fehler je 100 Wörter** = (falsch + fehlend + überzählig) ÷ 112 × 100. Das Blatt *Standardtext* im Testprotokoll rechnet das selbst aus.

| Fehler je 100 Wörter | Einschätzung |
|---|---|
| bis 5 | gut: Korrigieren geht schnell |
| 5 bis 10 | brauchbar: mit Ersetzungen und besserem Mikrofon nachbessern |
| über 10 | problematisch: Ursache suchen (Mikrofon, Empfindlichkeit, Umgebung) |

## 10. Abschlusskriterien

Der Pilot gilt als **erfolgreich**, wenn
1. alle **Muss**-Testfälle *OK* oder *Teilweise* sind und es keinen offenen Fehler der Schwere **A** gibt,
2. der Standardtext mit höchstens **10 Fehlern je 100 Wörter** erkannt wird (Ziel: 5),
3. im Fragebogen die Aussagen „erleichtert mir die Arbeit“ und „möchte weiter nutzen“ mindestens mit **4** bewertet sind,
4. die IT die Datenschutz- und Sicherheitstests (Block J) bestätigt und der Virenscanner-Befund bewertet ist.

Ist ein Kriterium nicht erfüllt, ist das kein Scheitern, sondern eine Entscheidungsgrundlage: Entweder lässt sich der Mangel beheben, oder Diktat ist für diesen Einsatz nicht geeignet.

**Vor dem Regelbetrieb zusätzlich nötig** (nicht Teil des Pilots, aber Voraussetzung): eine benannte verantwortliche Stelle ([VERFAHREN.md](VERFAHREN.md)), eine Code-Signatur, die Umstellung auf .NET 10 und Beteiligung von Personalrat, Schwerbehindertenvertretung und Datenschutz.

## 11. Ergebnis zusammenfassen

Am Ende fasst die IT zusammen:
- Zahl der Testfälle je Ergebnis (OK / Teilweise / Fehler / nicht getestet), getrennt nach Muss, Soll, Kann,
- offene Fehler mit Schwere,
- Fehler je 100 Wörter im Standardtext,
- Mittelwerte des Fragebogens,
- Empfehlung: weiterführen, nachbessern oder einstellen.

Die Rückmeldungen und Korrekturen werden in [PILOT.md](PILOT.md) festgehalten.
