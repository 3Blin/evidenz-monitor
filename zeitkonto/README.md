# Zeitkonto

Kleine Windows-App zur persönlichen Arbeitszeiterfassung – mit automatischem Start, Soll/Ist/Saldo,
Übertragungstabelle fürs Zeiterfassungssystem und Themen-Zeiten nach der Pomodoro-Methode.
Alles bleibt lokal (`%APPDATA%\Zeitkonto`), keine Installation, keine Admin-Rechte.

## Bedienung

**Heute**
- Arbeitstag startet automatisch (z. B. wenn Outlook oder Citrix läuft) – mit Meldung und „Rückgängig“ –
  oder per Knopf. **Feierabend** per Knopf; vergessen → Ende = letzte PC-Aktivität (in der Woche mit ⚠ markiert).
- Pause wird nach Arbeitszeitgesetz abgezogen (ab 6 h 30 min, ab 9 h 45 min), pro Tag überschreibbar.
- Anzeige: Netto heute, Soll, Rest, voraussichtliches Soll-Ende, Woche, Gleitzeitsaldo.
- **Themen:** Favoriten-Knopf klicken → Zeit läuft für dieses Thema. Nach 25 min Ton + Fenster
  „Weiter / Pause / Beenden“. Keine Antwort → Thema endet, Zeit läuft als allgemeine Arbeitszeit weiter.

**Woche / Übertragen**
- Kommen/Gehen/Pause/Abwesenheit/Notiz je Tag bearbeiten.
- 📋 kopiert einen Wert in die Zwischenablage → ins Zeiterfassungssystem einfügen → „Übertragen“ abhaken.
- Themen-Auswertung der Woche, Export als CSV (öffnet in Excel).

**Einstellungen**
- Soll pro Wochentag, Startsaldo, Pausenregel, Bundesland, ICS-Import freier Tage
- Auslöser: „Programm läuft“ (z. B. `outlook`, `wfica32`/`CDViewer` für Citrix), „Fenstertitel enthält“ (für Websites
  den Seitentitel), „Aktivität am PC“. Der Knopf „Laufende Programme & Fenster anzeigen“ hilft beim Einrichten.
- Pomodoro-Zeiten, Favoriten, Start mit Windows
- **Einstellungen exportieren/importieren** zum Weitergeben (enthält keine erfassten Zeiten).

Das Fenster schließt sich in die Taskleiste (Symbol mit Fortschrittsring: grün = Arbeitstag läuft,
orange = Thema, blau = Pomodoro-Pause). Beenden über Rechtsklick aufs Symbol.

## Einrichten und Aktualisieren

Ab Version 1.1.0 kommt Zeitkonto als **Ordner** statt als einzelne Exe. Den ganzen Ordner an seinen festen Platz legen
(z. B. `C:\Users\<du>\Tools\Zeitkonto\`) und `Zeitkonto.exe` starten. Die übrigen Dateien (DLLs, .NET-Laufzeit)
gehören dazu und müssen daneben liegen.
*Warum ein Ordner:* Eine komprimierte, selbstentpackende Einzel-Exe ähnelt dem Verfahren, mit dem Schadsoftware sich
tarnt. Virenscanner melden sie deshalb häufiger.

**Autostart** („Mit Windows starten“) legt eine Verknüpfung im Autostart-Ordner an (`Win + R` → `shell:startup`).
*Warum nicht mehr die Registry:* Den Schlüssel `HKCU\…\Run` nutzt auch Schadsoftware, Programme, die dort schreiben,
werden kritischer bewertet. Die Verknüpfung ist außerdem sichtbar und lässt sich von Hand löschen.

**Update von 1.0.x:** Alte `Zeitkonto.exe` beenden (Rechtsklick aufs Taskleistensymbol → Beenden) und löschen, den
neuen Ordner ablegen und einmal starten. Ein vorhandener Registry-Autostart wird dabei automatisch auf die
Verknüpfung umgestellt. Die erfassten Zeiten in `%APPDATA%\Zeitkonto` bleiben erhalten.
Wird der Ordner später verschoben: Haken bei „Mit Windows starten“ einmal heraus- und wieder hineinsetzen.

## Bauen

```
cd zeitkonto/src
dotnet publish -c Release -o ../publish
```
.NET 10 + Avalonia, Ordner mit `Zeitkonto.exe` und Laufzeit (Windows 10/11 x64).
