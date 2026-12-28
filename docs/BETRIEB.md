# Betriebsanleitung

Für Menschen, die Server und Netze betreuen, aber nicht programmieren. Zu jedem Schritt steht neben dem **Was** auch das **Warum**. Wer weiß, wozu ein Schritt dient, erkennt auch, wann er nötig ist und was fehlt, wenn er ausfällt.

Befehle werden im **Projektordner** ausgeführt, also dort, wo die Datei `package.json` liegt. Das Werkzeug `npm` sucht diese Datei im aktuellen Ordner. Sie enthält die Liste der Bausteine und die Kurzbefehle (`npm run …`) des Projekts. In einem anderen Ordner findet `npm` nichts.

## Wie das System aufgebaut ist

| Teil | Was es ist | Vergleich aus dem Betrieb |
|---|---|---|
| **Weboberfläche** (Next.js) | Die Seiten, die man im Browser sieht. Läuft auf Vercel oder lokal mit `npm start`. | Webserver mit Anwendung |
| **Datenbank** (PostgreSQL, meist bei Supabase) | Speichert Aufträge, Quellen, Inhalte, Bewertungen. Prüft selbst, wer was lesen darf (Zeilensicherheit). | Datenbankserver |
| **Sammellauf** (`npm run sammeln`) | Holt neue Beiträge aus den Quellen (RSS, Webseiten). | Skript, das wie ein Dienst regelmäßig läuft |
| **Auswertung** (`npm run auswerten`) | Sortiert Unpassendes aus, fasst gleiche Meldungen zusammen, bewertet. | Nachgelagerter Verarbeitungsjob |
| **Zeitplan** (GitHub Actions, `takt.yml`) | Startet Sammeln und Auswerten alle 15 Minuten. | Geplante Aufgabe / cron |

Die Trennung ist gewollt. Die Weboberfläche hat **keinen** direkten Datenbankzugang (`DATABASE_URL`) und liest nur über eine geprüfte Datenbankfunktion. Wird die Oberfläche angegriffen, liegt dort also kein Datenbankkennwort, das sich stehlen ließe (ADR 0005, siehe `docs/ENTSCHEIDUNGEN/`).

## Einmalig einrichten

1. **Node.js 22 oder neuer installieren** (nodejs.org).
   *Warum:* Node.js ist die Laufzeitumgebung, in der die Anwendung läuft, vergleichbar mit Java oder .NET für andere Programme. Ältere Versionen kennen Sprachfunktionen nicht, die der Code und die Bausteine nutzen. Die Anwendung startet dann mit unverständlichen Fehlern.

2. **Im Projektordner: `npm install`**
   *Warum:* Das Projekt bringt nur seinen eigenen Code mit, nicht die fremden Bausteine (Bibliotheken). `npm install` lädt sie in den Ordner `node_modules`, ähnlich wie `apt install` die Abhängigkeiten eines Pakets nachzieht. Welche Versionen genau geladen werden, legt `package-lock.json` fest. Deshalb bekommt jede Installation dieselben Versionen, auch Monate später. Der Ordner `node_modules` gehört nicht ins Repository, er lässt sich jederzeit neu erzeugen.

3. **Datei `.env.example` kopieren zu `.env` und ausfüllen.** Die drei `NEXT_PUBLIC_`-Werte zusätzlich in Vercel eintragen, siehe docs/VEROEFFENTLICHEN.md.
   *Warum:* Adressen, Kennwörter und Schlüssel stehen **nicht im Code**, sondern in Umgebungsvariablen. So kann derselbe Code gegen Test- und Produktivumgebung laufen, und Geheimnisse landen nie in der Versionsverwaltung. `.env` ist in `.gitignore` eingetragen und wird nicht mit hochgeladen. `.env.example` ist die Vorlage ohne echte Werte.
   *Warum zusätzlich in Vercel:* Die `.env` liegt nur auf deinem Rechner. Vercel baut und betreibt die Oberfläche auf eigenen Servern und kennt die Datei nicht. Die Werte müssen dort deshalb ein zweites Mal hinterlegt werden.
   *Warum die Vorsilbe `NEXT_PUBLIC_`:* Werte mit dieser Vorsilbe baut Next.js in die Seiten ein, die an den Browser gehen. Jeder Besucher kann sie also lesen. Dafür sind nur Werte gedacht, die öffentlich sein dürfen, etwa die Adresse der Datenbank-Schnittstelle und ihr öffentlicher Schlüssel. Was dieser Schlüssel darf, begrenzen die Zugriffsregeln der Datenbank. Geheimes bekommt diese Vorsilbe **nie**.

   - `DATABASE_URL`: Verbindung zur Datenbank (von Supabase oder lokal).
     *Warum:* Sammellauf, Auswertung und Migrationen schreiben direkt in die Datenbank und brauchen deshalb diese Verbindung mit Kennwort. Die Weboberfläche bekommt sie bewusst nicht (siehe oben).
   - `BYOK_ENCRYPTION_KEY`: Schlüssel zum Verschlüsseln der KI-Zugänge. Erzeugen mit:
     `node -e "console.log(require('crypto').randomBytes(32).toString('base64'))"`
     *Warum:* Nutzer können einen eigenen KI-Zugang (API-Schlüssel) hinterlegen („Bring your own key“). Er wird **verschlüsselt** in der Datenbank gespeichert. Wer nur die Datenbank oder eine Sicherung davon erbeutet, kann damit nichts anfangen. Der Befehl erzeugt 32 zufällige Bytes. Das ist die Schlüssellänge des Verfahrens (AES-256-GCM, das zugleich Manipulationen erkennt), andere Längen lehnt die Anwendung ab.
     **Diesen Wert sichern, getrennt von der Datenbanksicherung.** *Warum:* Ohne den Schlüssel sind die gespeicherten KI-Zugänge nicht mehr zu entschlüsseln, dann muss jeder Nutzer seinen neu hinterlegen. Liegen Schlüssel und Datenbanksicherung am selben Ort, bringt die Verschlüsselung nichts mehr.
   - `LOG_LEVEL`: `info` im Normalbetrieb, `debug` zur Fehlersuche.
     *Warum:* `debug` schreibt deutlich mehr Zeilen. Das hilft bei der Fehlersuche, bläht aber im Dauerbetrieb die Protokolle auf.

4. **Datenbankstruktur anlegen: `npm run migrate`**
   Das legt Tabellen, Zugriffsregeln und die Datenbankfunktionen an. Ohne diesen Schritt bleibt das Dashboard leer.
   *Warum Migrationen statt „Tabellen von Hand anlegen“:* Jede Änderung an der Datenbankstruktur liegt als nummerierte Datei im Ordner `migrations/` (`0001_…`, `0002_…`). Das Werkzeug merkt sich in einer eigenen Tabelle (`pgmigrations`), welche Dateien schon eingespielt sind, und führt nur die neuen aus. Vergleichbar ist das mit den Update-Skripten einer Fachanwendung, die nach Versionsnummer der Reihe nach laufen. So hat jede Umgebung garantiert dieselbe Struktur, und auch die **Zugriffsregeln** stehen nachprüfbar im Repository, statt irgendwann von Hand in einer Konsole gesetzt worden zu sein. Beim ersten Test genau dieser Regeln fiel ein Fehler auf, der jeden Auftrag öffentlich gemacht hätte (ADR 0006).

5. **Ersten Beobachtungsauftrag anlegen: `npm run seed`**
   Ohne einen Auftrag hat der Sammellauf nichts zu tun und bricht mit einer Meldung ab.
   *Warum:* Die Software selbst kennt kein Thema. Was beobachtet wird (Suchbegriffe, Quellen, Regeln), sind **Daten** in der Datenbank, nicht Code. `seed` legt zwei Beispielaufträge an, damit es etwas zu sehen gibt und klar wird, dass derselbe Ablauf für jedes Thema funktioniert. Weitere Aufträge legt man in der Oberfläche an. Die Beispielaufträge sind ohne Anmeldung lesbar (`oeffentliche_demo`). Vor dem Produktivbetrieb bitte prüfen, siehe „Grenzen“.

Fehlt ein Pflichtwert, startet die Anwendung nicht und sagt genau, welcher.
*Warum so streng:* Würde sie trotzdem starten, fiele der Fehler erst viel später auf, an einer Stelle, die mit der Ursache scheinbar nichts zu tun hat. Ein sofortiger, klarer Abbruch spart die Fehlersuche.

## Starten

- Entwicklung (mit automatischem Neuladen): `npm run dev`
- Betrieb: `npm run build`, danach `npm start`
- Erreichbar unter `http://localhost:3000`

*Warum zwei Arten:* `dev` übersetzt jede Seite erst beim Aufruf und lädt bei Codeänderungen neu. Das ist bequem beim Entwickeln, aber langsam und nicht für den Dauerbetrieb gedacht. `build` übersetzt und optimiert alles **einmal vorab** und prüft dabei auch auf Fehler. `start` liefert dann nur noch das fertige Ergebnis aus. Ein fehlerhafter Stand fällt so schon beim Bauen auf und nicht erst beim Nutzer.

## Stoppen

Im Terminalfenster `Strg + C`.
*Warum:* `npm start` läuft als Vordergrundprozess im Terminal und nicht als Dienst. Schließt man das Fenster, endet die Anwendung ebenfalls. Für einen echten Dauerbetrieb auf eigenem Server würde man sie als Dienst einrichten (systemd, Windows-Dienst o. Ä.). Das ist hier nicht vorgesehen, weil die Oberfläche bei Vercel läuft.

## Quellen abrufen

Ein Sammellauf: `npm run sammeln`
Auswertung (Gruppierung, Bewertung): `npm run auswerten`

*Warum zwei getrennte Schritte:* Abrufen ist langsam und hängt von fremden Servern ab. Auswerten arbeitet nur mit Daten, die schon in der Datenbank liegen. Durch die Trennung kann man nach einer Regeländerung neu auswerten, ohne alle Quellen erneut abzufragen. Und ein ausgefallener Abruf blockiert die Auswertung nicht.

`npm run sammeln` ruft nur die Aufträge ab, die gerade **fällig** sind. Mit `npm run sammeln -- --alle` werden alle abgerufen, unabhängig von ihrer Taktung. Das ist gedacht für den ersten Lauf und die Fehlersuche.
*Warum die zwei Bindestriche:* Alles nach `--` reicht `npm` unverändert an das Skript weiter. Ohne `--` würde `npm` versuchen, `--alle` selbst zu verstehen.

### Im Dauerbetrieb: der Zeitplan

Der Workflow `.github/workflows/takt.yml` ruft alle 15 Minuten an und führt `sammeln` und `auswerten` aus. Er klopft nur an; abgerufen wird, was fällig ist. Ist nichts fällig, endet der Lauf nach Sekunden mit `Kein Auftrag faellig`.
*Warum GitHub Actions und nicht ein Zeitplan bei Vercel:* Die Läufe brauchen den direkten Datenbankzugang (`DATABASE_URL`), die Weboberfläche soll ihn aber nie haben (siehe oben). Ein Zeitplan bei Vercel liefe in der Umgebung der Oberfläche und bräuchte den Zugang dort. GitHub Actions ist hier einfach eine fremde Maschine, die zur geplanten Zeit dieselben Befehle ausführt, die man auch von Hand eingeben würde (ADR 0012).
*Warum anklopfen statt fester Zeiten je Auftrag:* Jeder Auftrag hat seinen eigenen Takt (siehe unten). Ein einziger Zeitplan, der oft nachfragt, ist einfacher als einer pro Auftrag.

**Einmalig einzurichten:** In GitHub unter *Settings → Secrets and variables → Actions → New repository secret* ein Geheimnis namens `DATABASE_URL` anlegen. Den Wert findest du bei Supabase unter *Project Settings → Database → Connection string*, Variante **Session pooler**; das Platzhalter-Passwort darin durch dein Datenbankkennwort ersetzen.
*Warum ein „Secret“:* Der Workflow liegt öffentlich lesbar im Repository und darf deshalb kein Kennwort enthalten. GitHub speichert Secrets verschlüsselt, gibt sie nur dem laufenden Workflow und schwärzt sie in den Protokollen.
*Warum „Session pooler“:* Die Maschinen von GitHub haben oft nur IPv4. Die direkte Supabase-Verbindung ist je nach Projekt nur per IPv6 erreichbar, der Pooler dagegen per IPv4. Außerdem bündelt er Verbindungen, sodass viele kurze Läufe die Datenbank nicht mit Verbindungen fluten.

Ohne dieses Geheimnis läuft der Workflow durch, meldet eine Warnung und überspringt die beiden Schritte. Er schlägt bewusst nicht fehl: Ein dauerhaft rotes Projekt, dessen Rotfärbung nur „noch nicht eingerichtet“ bedeutet, gewöhnt einem das Hinsehen ab.

Von Hand auslösen geht unter *Actions → Takt → Run workflow*; dort lässt sich auch ankreuzen, dass alle Aufträge abgerufen werden sollen.

### Wie oft wird abgerufen?

Das stellst du je Auftrag unter *Verwalten → Auftrag* ein, und zwar als Bereich statt als festen Wert:

- **Mindestens alle … Minuten**: der schnellste Takt. Nicht unter 5 Minuten.
- **Höchstens alle … Minuten**: der langsamste Takt bei anhaltendem Leerlauf.

Dazwischen stellt sich der Takt selbst ein: Bringt ein Abruf neue Beiträge, halbiert sich der Abstand; bringt er nichts, verdoppelt er sich. Ein neuer Auftrag beginnt an der Untergrenze. Der derzeitige Takt und der nächste Abruf stehen unter den beiden Feldern.

*Warum ein Bereich:* Ein fester kurzer Takt fragt ruhige Themen unnötig oft ab. Das belastet fremde Server und führt eher zu Sperren. Ein fester langer Takt verpasst den Moment, in dem ein Thema heiß wird. Der Bereich passt sich an. *Warum mindestens 5 Minuten:* Viele Anbieter sperren Abrufer, die häufiger anfragen. Außerdem klopft der Zeitplan ohnehin nur alle 15 Minuten an.

Beispiel: Untergrenze 30 Minuten, Obergrenze 8 Stunden. Passiert nichts, geht der Takt in vier Leerläufen auf 8 Stunden hoch; kommt wieder Bewegung ins Thema, ist er nach vier Abrufen zurück bei 30 Minuten.

Ob eine Quelle als Feed oder als Webseite gelesen wird, entscheidet ihre Adresse: Endet sie auf `.rss`, `.xml`, `.atom` oder enthält sie `/feed`, wird sie als Feed gelesen, sonst als einzelne Webseite.
*Warum:* Ein Feed liefert strukturierte Einträge mit Titel, Datum und Verweis. Eine Webseite muss erst zerlegt werden und liefert weniger verlässliche Angaben. Wo es einen Feed gibt, ist er die bessere Wahl.

## Quellen finden, wenn ein Auftrag zu wenig liefert

Ein Auftrag ohne Quellen sammelt nichts. Zwei Wege, welche zu bekommen:

1. **Schnell, ohne Zusatzwerkzeug:** In der Verwaltung unter *Filterregeln* → *Vorschlag von der KI*. Nennt neben den Begriffen auch Quellen, allerdings aus dem Gedächtnis des Sprachmodells. Es kann Adressen erfinden.
2. **Belastbar:** `sammler/notebooklm/` durchsucht das Netz wirklich. Läuft auf deinem Rechner, schreibt eine Datei, die du in der Verwaltung unter *Quellen aus einer Recherche übernehmen* einfügst. Anleitung und Warnhinweise stehen in `sammler/notebooklm/README.md`.

In beiden Fällen entscheidest du je Eintrag, was angelegt wird.
*Warum nicht automatisch übernehmen:* Ein Sprachmodell kann plausible, aber falsche Adressen nennen. Eine falsche Quelle verfälscht still die Ergebnisse. Die Entscheidung bleibt deshalb bei einem Menschen (ADR 0013).

## Inhalte von einem eigenen Sammler einliefern

Kanäle mit Anmeldezwang ruft die Software nicht selbst ab. Ein eigener Agent kann sie einliefern.
*Warum nicht im Kern:* Für solche Kanäle bräuchte der Kern Zugangsdaten zu fremden Konten und müsste Anmeldungen nachahmen. Das ist rechtlich und technisch heikel und bricht bei jeder Änderung des Anbieters. Wer das braucht, betreibt es getrennt und liefert nur die Ergebnisse ein (ADR 0002).

Dafür braucht er ein Token, das zu genau einem Beobachtungsauftrag gehört. Anlegen (Token selbst ausdenken, mindestens 24 Zeichen, danach **nicht mehr auslesbar**, die Datenbank speichert nur den Prüfwert):

```
TOKEN=$(node -e "console.log(require('crypto').randomBytes(24).toString('base64url'))")
echo "Token merken: $TOKEN"
psql "$DATABASE_URL" -c "INSERT INTO ingest_tokens (auftrag_id,bezeichnung,token_hash)
  VALUES ('DIE-AUFTRAGSKENNUNG','Mein Sammler',
          encode(sha256(convert_to('$TOKEN','utf8')),'hex'));"
```

*Warum nur der Prüfwert (SHA-256):* Es ist dasselbe Prinzip wie bei Passwörtern. Die Datenbank kann prüfen, ob ein vorgelegtes Token stimmt, kann es aber selbst nicht verraten. Wer die Tabelle ausliest, erbeutet damit kein gültiges Token.
*Warum ein Token je Auftrag:* Ein verlorenes Token gefährdet nur diesen einen Auftrag und lässt sich einzeln abschalten.

Einliefern:

```
curl -X POST https://MEINE-ADRESSE/api/v1/ingest \
  -H "Authorization: Bearer $TOKEN" -H "Content-Type: application/json" \
  -d '{"quelle":{"url":"https://sammler.example/kanal","herausgeber":"Mein Sammler"},
       "inhalte":[{"url":"https://beispiel.example/1","titel":"Meldung",
                   "auszug":"Kurzer Auszug","veroeffentlichtAm":"2026-07-25T10:00:00Z"}]}'
```

Höchstens 50 Inhalte je Anfrage. Die Antwort nennt, wie viele angenommen und wie viele als Dublette übersprungen wurden.
*Warum die Grenze:* Kleine Pakete halten jede Anfrage kurz und schützen den Server vor übergroßen Einlieferungen. Schlägt eine fehl, wiederholt man nur dieses Paket. Dubletten erkennt die Datenbank an einer Prüfsumme aus Titel und Auszug je Quelle, deshalb schadet eine Wiederholung nicht.

Ein Token abschalten:
`UPDATE ingest_tokens SET aktiv=false WHERE bezeichnung='Mein Sammler';`
*Warum abschalten statt löschen:* Die bisher eingelieferten Inhalte bleiben ihrem Absender zugeordnet, nachvollziehbar wie ein gesperrtes statt gelöschtes Benutzerkonto.

## Anmelden und verwalten

Anmeldung läuft ohne Passwort: Auf `/anmelden` die E-Mail-Adresse eintragen, den zugeschickten Link öffnen, fertig. Der Link gilt nur kurz und nur einmal.
*Warum ohne Passwort:* Eine eigene Passwortverwaltung (Speichern, Zurücksetzen, Sperren nach Fehlversuchen) ist die häufigste Sicherheitsfalle selbst gebauter Anwendungen. Die Anmeldung übernimmt deshalb Supabase. Der Zugang hängt am E-Mail-Postfach, das ohnehin geschützt ist (ADR 0001, ADR 0009).

Angemeldet stehen unter „Verwalten“ zur Verfügung:

- **Aufträge anlegen und bearbeiten**: Name, Fragestellung, Suchbegriffe, Pflicht- und Ausschlussbegriffe, nötige Trefferzahl, Abrufabstand, ob der Auftrag aktiv ist und ob er ohne Anmeldung lesbar sein soll.
- **Quellen verwalten**: hinzufügen, abschalten, als themenspezifisch markieren, löschen. Abschalten statt löschen erhält die bisherigen Beiträge als Belege.
- **Eigener KI-Zugang**: Der Schlüssel wird auf dem Server verschlüsselt und nie wieder herausgegeben. Ein neuer Eintrag ersetzt den alten.
  *Warum nie wieder herausgegeben:* Was die Oberfläche nicht anzeigen kann, kann auch ein Angreifer mit übernommener Sitzung nicht abgreifen.

Änderungen an den Relevanzregeln wirken beim nächsten `npm run auswerten`. Ein neuer Sammellauf ist dafür nicht nötig, die Inhalte sind schon da.

## Suchbegriffe und Relevanz über die Datenbank anpassen

Dasselbe geht auch ohne Oberfläche, etwa in einem Skript oder wenn die Anmeldung noch nicht eingerichtet ist. Alle Angaben gehören zum Auftrag; der Programmcode wird dafür nicht angefasst.
*Warum Regeln als Daten und nicht im Code:* Fachliche Einstellungen ändern sich oft. Stünden sie im Code, bräuchte jede Anpassung eine neue Programmversion. Als Daten ändert man sie wie jede andere Einstellung (ADR 0008).

Aktuellen Stand ansehen:

```
psql "$DATABASE_URL" -c "SELECT name, suchbegriffe, pflichtbegriffe,
  ausschlussbegriffe, mindest_treffer FROM auftraege;"
```

Ändern, zum Beispiel:

```
psql "$DATABASE_URL" -c "UPDATE auftraege SET
  suchbegriffe = ARRAY['Windows 11','25H2','Update','KB','Treiber','Bluescreen'],
  pflichtbegriffe = ARRAY['Windows'],
  ausschlussbegriffe = ARRAY['Anzeige'],
  mindest_treffer = 1
  WHERE name = 'Windows 11 Updates & Probleme';"
```

Was die vier Angaben bedeuten:

- **suchbegriffe**: Davon müssen mindestens `mindest_treffer` viele vorkommen.
- **pflichtbegriffe**: *Alle* müssen vorkommen, sonst fliegt der Beitrag raus. Das ist der wirksamste Hebel gegen unpassende Meldungen.
- **ausschlussbegriffe**: Kommt einer vor, ist der Beitrag raus, egal was sonst passt.
- **mindest_treffer**: höher setzen, wenn einzelne allgemeine Begriffe zu viel hereinlassen.

*Warum so viele Stellschrauben:* Im ersten Betrieb hatten 6 von 24 Aussagen nichts mit dem Thema zu tun. Ein Wort wie „Update“ kommt in fast jedem IT-Artikel vor. Erst die Kombination aus Pflichtbegriff und Mindesttreffern trennt sauber (ADR 0008).

Begriffe treffen nur am **Wortanfang**: „KB“ findet „KB5000001“, „Update“ findet „Updates“, aber keiner von beiden trifft mitten in einem fremden Wort.
*Warum:* Sonst träfe etwa „Update“ auch in „Firmwareupdate-Liste“ eines ganz anderen Themas oder „Arbeit“ in „Zusammenarbeit“. Der Wortanfang ist ein guter Kompromiss zwischen „zu streng“ (nur ganze Wörter, dann fehlt „Updates“) und „zu locker“.

Bei Quellen, die schon auf das Thema begrenzt sind (ein reines Windows-Forum, ein Feed mit Suchabfrage), sollten die Pflichtbegriffe nicht verlangt werden, denn Forenbeiträge schreiben selten dazu, worum es geht:

```
psql "$DATABASE_URL" -c "UPDATE quellen SET themenspezifisch = true
  WHERE url LIKE '%elevenforum%' OR url LIKE '%r/Windows11%';"
```

*Warum das wichtig ist:* Gerade solche Foren melden Probleme oft zuerst („Seit dem Update startet mein Drucker nicht mehr“), ohne das Wort „Windows“ zu nennen. Ohne diese Markierung fielen die wertvollsten Frühwarnungen heraus.

Nach jeder Änderung `npm run auswerten`. Der Lauf meldet, wie viele Inhalte geprüft und wie viele aussortiert wurden. Der Sammellauf ist dafür nicht nötig, die Inhalte sind schon da.

## Sichern

- **Bei Supabase:** Tägliche Sicherungen laufen automatisch. Im Supabase-Dashboard unter „Database → Backups“ prüfen und dort auch manuell auslösen.
- **Bei eigener Datenbank:**
  `pg_dump "$DATABASE_URL" > sicherung-$(date +%F).sql`
  Die Datei außerhalb des Servers aufbewahren. Zusätzlich die `.env` sichern, die den Verschlüsselungsschlüssel enthält, getrennt von der Datenbanksicherung.

*Warum `pg_dump` statt die Datenbankdateien zu kopieren:* `pg_dump` erzeugt einen in sich stimmigen Stand, auch während die Datenbank läuft. Kopierte Rohdateien einer laufenden Datenbank sind oft unbrauchbar.
*Warum getrennt aufbewahren:* Wer Sicherung **und** Schlüssel zusammen erbeutet, kann die KI-Zugänge entschlüsseln. Liegt beides auf demselben Server, gehen bei dessen Ausfall beide verloren.

## Wiederherstellen

1. Leere Datenbank bereitstellen und `DATABASE_URL` darauf zeigen lassen.
2. `psql "$DATABASE_URL" < sicherung-JJJJ-MM-TT.sql`
3. `.env` mit dem **ursprünglichen** `BYOK_ENCRYPTION_KEY` einspielen.
   *Warum der ursprüngliche:* Mit einem neuen Schlüssel lassen sich die gesicherten KI-Zugänge nicht entschlüsseln.
4. `npm run build && npm start`, danach im Dashboard prüfen, ob Quellen und Aussagen wieder da sind.

Die Wiederherstellung einmal im Ruhezustand üben: Eine Sicherung, die nie zurückgespielt wurde, ist keine Sicherung.

## Aktualisieren

1. Neue Version holen (`git pull` oder neue Dateien einspielen).
2. `npm install`
   *Warum:* Eine neue Version kann neue oder andere Bausteine brauchen. `package-lock.json` hat sich dann mitgeändert, und `npm install` gleicht `node_modules` daran an.
3. `npm run migrate`: spielt neue Datenbankänderungen ein.
   *Warum:* Der neue Code erwartet womöglich neue Tabellen oder Spalten. Bereits eingespielte Migrationen werden übersprungen, deshalb schadet der Befehl nie.
4. `npm audit`: meldet Sicherheitslücken in verwendeten Bausteinen. Bei Befunden: `npm audit fix`, danach `npm test` und `npm run build`.
   *Warum:* Die meisten Lücken stecken nicht im eigenen Code, sondern in fremden Bausteinen, oft in solchen, die ein anderer Baustein mitbringt. `npm audit` gleicht die installierten Versionen mit einer Datenbank bekannter Lücken ab, ähnlich einem Schwachstellenscanner für Pakete. *Warum danach testen:* Ein Update kann Verhalten ändern. Tests und Build zeigen, ob noch alles funktioniert, bevor es in Betrieb geht.
   Achtung: In `package.json` stehen unter `overrides` drei fest gesetzte Versionen (postcss, sharp, minimatch).
   *Warum es die gibt:* Diese Bausteine werden nicht direkt verwendet, sondern von anderen Bausteinen mitgebracht, und zwar in alten Versionen mit bekannten Sicherheitslücken. `overrides` zwingt eine sichere Version, ohne den ganzen übergeordneten Baustein zu tauschen (ADR 0003 für postcss und sharp; minimatch kam später hinzu, ein Grund ist nicht dokumentiert, vermutlich ebenfalls ein Sicherheitsbefund).
   *Warum nach größeren Next.js-Updates prüfen:* Bringt Next.js selbst eine neuere Version mit, wird der Override überflüssig. Im schlechtesten Fall hält er dann eine ältere Version fest als nötig. Prüfen: Eintrag probeweise entfernen, `npm install`, `npm audit`. Bleibt alles ohne Befund, darf er weg.
5. `npm test && npm run build`, dann neu starten.
   *Warum `&&`:* Der Build startet nur, wenn die Tests fehlerfrei waren. Ein Stand mit Fehlern wird so gar nicht erst gebaut.

## Wenn etwas nicht geht

- **Anwendung startet nicht, Meldung „Konfiguration unvollständig“:** Der genannte Wert fehlt in `.env` (oder bei Vercel in den Umgebungsvariablen).
- **Seite zeigt „Interner Fehler“:** Meist ist die Datenbank nicht erreichbar. Verbindung prüfen (`DATABASE_URL`), Datenbank starten.
  *Warum so allgemein:* Die Oberfläche zeigt bewusst keine technischen Einzelheiten, nur eine Vorgangsnummer. Fehlermeldungen mit Servernamen oder Tabellenstruktur wären eine Hilfe für Angreifer. Die Einzelheiten stehen im Protokoll (siehe unten).
- **Einzelne Quellen liefern nichts:** Im Dashboard steht „X Quellen nicht erreichbar“. Häufige Gründe: Feed-Adresse geändert, Sperre durch den Anbieter (dann Quelle deaktivieren oder über einen externen Sammler einliefern lassen).
- **Logs lesen:** Die Anwendung schreibt JSON-Zeilen ins Terminal. Jede Anfrage hat eine `correlationId`, dieselbe Nummer taucht in der Fehlermeldung der Oberfläche auf. Mit ihr findet man alle zugehörigen Einträge: `npm start | grep "DIE-NUMMER"`.
  *Warum JSON:* Jede Zeile ist maschinenlesbar und lässt sich ohne Umbau in eine Protokollsammlung übernehmen (Graylog, ELK, Loki) und dort nach Feldern filtern. *Warum die Nummer:* Ein Nutzer meldet „Fehler 3f9a…“, und du findest genau die Zeilen dieser einen Anfrage, statt in Tausenden zu suchen.
- **Alles neu prüfen:** `npm test` (Tests), `npm run lint` (Regelverstöße), `npm run typecheck` (Typfehler). Alle drei müssen fehlerfrei sein.
  *Warum drei Prüfungen:* Tests prüfen, ob das Programm das Richtige tut. Lint findet riskante oder schlampige Stellen im Code. Der Typcheck findet Fehler, bei denen falsche Arten von Werten zusammenkommen, etwa Text, wo eine Zahl erwartet wird. Dieselben Prüfungen, dazu Migrationen gegen eine Testdatenbank, Tests mit Abdeckungsmessung, `npm audit` und der Build, laufen automatisch bei jedem Push auf `main` und bei jedem Pull Request (Workflow `pruefung.yml`). So wird kein fehlerhafter Stand zusammengeführt.

## Grenzen im aktuellen Stand

- Anmeldung und Mehrbenutzerbetrieb sind eingebaut (Magic Link, ADR 0009). Im Supabase-Projekt müssen dafür Site-URL und Rückkanal-Adressen eingetragen sein, siehe docs/VEROEFFENTLICHEN.md, sonst führt der Anmeldelink ins Leere.
  *Warum:* Supabase schickt den Anmeldelink nur an Adressen, die ausdrücklich freigegeben sind. So kann niemand einen Link erzeugen, der auf eine fremde Seite umleitet und die Anmeldung abgreift.
- Aufträge mit `oeffentliche_demo` sind ohne Anmeldung lesbar. Vor dem echten Produktivbetrieb je Auftrag bestätigen, dass er keine persönlichen Angaben enthält, oder das Feld abschalten.
- Die KI-Analyse ist gebaut und getestet, aber noch nicht in den Sammellauf eingehängt; bis dahin arbeitet die Vorklassifikation.
- Benachrichtigungen, Widerspruchsanzeige und Handlungsempfehlungen sind geplant, aber nicht Teil dieses Ausbaustands.

## Mehr Hintergrund

Die ausführlichen Begründungen aller Grundsatzentscheidungen stehen in `docs/ENTSCHEIDUNGEN/`, eine Kurzfassung in `docs/ENTSCHEIDUNGEN/UEBERSICHT.md`. Jede Entscheidung ist dort mit Kontext, Abwägung und Folgen beschrieben, auch die verworfenen Alternativen.
