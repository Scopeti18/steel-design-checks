# Steel Design Checks 0.6 für Windows

[English overview](README.md) · [Română](README.ro.md)

**[Aktuelle Windows-Version herunterladen](https://github.com/Scopeti18/steel-design-checks/releases/latest)**. Wählen Sie `SteelDesignChecks-Windows.zip` für die Anwendung mit Beispielen und PDF-Nachweisen oder `SteelDesignChecks.exe` für die Anwendung allein. Die Programmdatei ist nicht signiert. Vergleichen Sie die SHA-256-Prüfsumme mit dem Eintrag in `SHA256SUMS.txt` auf der Seite der Version.

Um die Anwendung aus dem Quellcode zu erstellen, führen Sie im Projektordner in PowerShell `powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File .\build.ps1 -Package` aus. Entpacken Sie `dist\SteelDesignChecks-Windows.zip` und starten Sie `SteelDesignChecks.exe`.

Steel Design Checks prüft einzelne Stahlstäbe und Teile von Verbindungen. Geben Sie die **Bemessungswerte der Schnittgrössen** von Hand ein. Tragwerksanalyse und Lastkombinationen bleiben ausserhalb der Anwendung.

## Quersteifen

**Steifen** übernimmt Profil und Stahlgüte aus **Bauteile**. Änderungen dieser Angaben gelten in beiden Modulen. Beim Öffnen älterer Projekte ist die lokale Kraft null. Beispiele sind das [Endauflager HEA 200 nach EC3](examples/Rigidizari-EC3.metal) und die [Einzellast auf HEB 300 nach SIA](examples/Steifen-SIA.metal).

1. Wählen Sie IPE, HEA, HEB, HEM oder einen geschweissten I-Träger. Geben Sie die Auflagerkraft oder Einzellast FEd in kN und ihre wirksame Länge ss in Trägerlängsrichtung ein. Beim Endauflager ist d der Abstand von der Lastachse zum Trägerende. Für SIA wird die Längsdruckspannung σx,Ed am Übergang zwischen Steg und Flansch benötigt.
2. Wählen Sie ein symmetrisches Steifenpaar. **An Profil anpassen** schlägt Abmessungen vor. Prüfen Sie die Breite bs ab Stegoberfläche, die Dicke ts, die Ausschnitte c mit 45°, die wirksame Nahtdicke a und bei SIA den Schweisszusatz fuE. Ziehen dreht die Ansicht, ein Doppelklick setzt sie zurück. **F1** zeigt den Steg ohne Steifen.
3. Prüfen Sie die seitlichen Halterungen und den Knicklängenfaktor k. Der Vorgabewert beträgt 1. Geben Sie den separat ermittelten Druckkraftanteil ΔNEd aus Schub ein. Für das Steifenpaar zählt FEd + ΔNEd. Der Vergleich mit dem unversteiften Steg wird getrennt ausgewiesen.
4. **Dicke übernehmen** wählt die erste passende ganzzahlige Dicke von 3 bis 40 mm bei unveränderter Breite und Naht. Lieferbarkeit und konstruktive Anforderungen separat prüfen. **Ctrl+S** speichert das Projekt, **Ctrl+E** den PDF-Nachweis des aktiven Moduls mit Skizze.

### Anwendungsgrenzen

- Statischer Teilnachweis für eine zentrische Einzellast auf einem seitlich und gegen örtliche Verdrehung gehaltenen Flansch. Isoliertes Steifenpaar über die volle Steghöhe, gleicher Stahl, passgenauer Kontakt, vier gleichmässig beanspruchte Kehlnähte am Steg. Für den Kontakt wird nur die Nettofläche beider Steifen angesetzt. Flansche, Flanschnähte, Lager, Schubfeld, Endpfosten, Interaktionen, Ermüdung und Brand separat prüfen. Bei einseitiger Steife werden nur Geometrie und Vergleich ohne Steife angezeigt. Die Exzentrizität erfordert eine eigene Berechnung.
- **Eurocode 3**. Für den Vergleich [EN 1993-1-5 §6](https://www.phd.eng.br/wp-content/uploads/2015/12/en.1993.1.5.2006.pdf#page=29) mit [A1:2017](https://cdn.standards.iteh.ai/samples/62444/91211c5d6c764ee29874cdd1447ec014/SIST-EN-1993-1-5-2007-A1-2017.pdf#page=6), Typ c am Ende bzw. Typ a im langen Feld. Steifen gemäss §9 mit Kurve c, Lcr = k (h - 2tf), vereinfachtem Drillknickkriterium nach [JRC, Bild 9.7](https://eurocodes.jrc.ec.europa.eu/sites/default/files/2021-12/EUR22898EN.pdf#page=136) und Stegnähten nach EN 1993-1-8 §4.5 und §4.11.
- **SIA**. Vorbemessung nach [SIA 263:2013](https://shop.sia.ch/normenwerk/ingenieur/263_2013_d/D/Product) §4.6. Lcr = k (h - tf), mitwirkende Stegbreite 12tw am Ende bzw. 25tw im Feld. Knickkurve c als Annahme. In beiden Normmodellen wird die Stegbreite am Ende symmetrisch begrenzt. Abstände zu anderen Steifen prüfen. Die Abschätzung für den unversteiften Steg stützt sich auf die [Ausgabe 2003](https://studylib.net/doc/28587182/62076197-sia-263) und einen Zahlenvergleich mit einem [Beispiel zur Ausgabe 2013](https://structuralengineeringtools.com/en/buildings/design/steel/stiffener/transverse-web/). **Gleichung (15) im Original 2013 prüfen.** [SIA-Korrektur](https://shop.sia.ch/2775b8ac-1bc4-4390-af2d-3b6498b65ab3/D/DownloadAnhang#page=2) zu Anschlussteil und Schweissnähten beachten.

## Verformungen im Überblick

Klicken Sie in **Bauteile** oder **Verbindungen** neben **Nachweis** auf **ⓘ** oder drücken Sie **F1**. Der Einstieg richtet sich nach dem aktiven Nachweis. Unter den **32 Darstellungen** können Sie nach Begriffen wie «Beulen», «P-Delta» oder «Abstützkräfte» suchen.

Das **Projektprofil** wird für passende Darstellungen übernommen. Dies gilt für IPE, HEA, HEB, HEM, UPN, LNP, RRW, ROR, Flachstahl und geschweisste I-Profile. In der Liste oben können Sie die Form wechseln, ohne das Projekt zu ändern. Passt der Querschnitt nicht zum Phänomen, erscheint ein **Beispielprofil**. Die letzte Auswahl bleibt für passende Darstellungen erhalten.

- Vergleichen Sie beim LNP die Hauptachsen u und v und bei RRW und ROR das örtliche Beulen. Beim Beulen mit Querschnittsverzerrung wird ein kaltgeformtes C-Profil mit Randlippen gezeigt.
- Vergleichen Sie die [Torsion nach Saint-Venant mit der Wölbkrafttorsion](https://steelconstruction.info/upload/Wiki-Files/6/6f/Sci_p385.pdf#page=20). Weitere Darstellungen zeigen Plastifizierung, Fliessgelenk und P–Δ-Effekt. Bei der Plastifizierung beginnt der Regler **Last** mit dem Fliessbeginn.
- In **Verbindungen** zeigt die Schraube je nach Projekteinstellung eine oder zwei Scherfugen. Weitere Darstellungen zeigen Doppelkehlnaht, Durchstanzen unter dem Schraubenkopf, Lochleibung, Nettoquerschnittsbruch, Blockversagen und Abstützkräfte. Rot markiert kritische Bereiche.
- Mit **Animation** starten und mit **Pause** anhalten. Der Schieberegler **Verformung** reicht von der Ausgangsform links bis zur vergrösserten Verformung rechts. Eine manuelle Änderung hält die Animation an.
- Mit **Ausgangsform** blenden Sie die gestrichelte Referenz ein. Orange Pfeile kennzeichnen die Belastung. Vergleichen Sie **Biegedrillknicken** mit **Stegbeulen** oder **Flanschbeulen** im Schnitt in Feldmitte.
- Mit **Esc** oder **Schliessen** kehren Sie zum Projekt zurück.

Die Querschnitte und Verbindungen sind schematisch dargestellt. Geringe Wanddicken und Verformungen sind zur Veranschaulichung überhöht. Die Animationen geben keine berechneten Verschiebungen, Widerstände oder Versagensformen des Projekts an. Die Darstellungen sind offline verfügbar und unabhängig vom PDF-Nachweis.

## Stabstabilität und Interaktionen

Öffnen Sie **Bauteile → Stabilität · N, My, Mz, V**. Das Startbeispiel zeigt ein HEA 200. Im Modus «Querschnitt» übernimmt die Schaltfläche **Druck · auch Stabilität prüfen** die bisherigen Schnittgrössen. Kontrollieren Sie auch die Knicklängen und Vy. **Ctrl+E** speichert die Nachweise der aktiven Kombination und der gewählten Norm in einem PDF.

1. Geben Sie die Druckkraft N und die Querkräfte Vy und Vz in kN, My und Mz in kNm und die wirksamen Knicklängen um y und z in m ein. Verwenden Sie die maximalen Beträge derselben Bemessungskombination, einschliesslich Zwischenextrema. Fehlende Beanspruchungen auf 0 setzen. Bei EC3 gegebenenfalls globale Effekte zweiter Ordnung berücksichtigen. Für SIA (50) Momente erster Ordnung einsetzen.
2. Für die automatische Mcr-Berechnung bei doppelsymmetrischen, prismatischen I/H-Profilen die Länge Lb zwischen Gabellagern mit freier Verwölbung angeben. Es gelten k = kw = 1 und Lastangriff im Schubmittelpunkt. Wählen Sie ein konstantes Moment, Endmomente mit linearem Verlauf, volle Gleichlast oder eine mittige Einzellast. Die beiden letzten Fälle gelten für einfache Lagerung ohne Endmomente. Die App prüft das Gleichgewicht der manuell eingegebenen Schnittgrössen nicht.
3. Nur beim linearen Verlauf wird das vorzeichenbehaftete Verhältnis ψ der inneren Endmomente benötigt. Der betragsmässig kleinere Wert steht im Zähler. Beispiel 80 und -40 kNm ergeben ψ = -0.5. Zwischen den Tabellenwerten wird C1 linear interpoliert. Siehe [NCCI SN003b, Gleichung 3 und Tabellen 3.1–3.2](https://steelconstruction.info/upload/Wiki-Files/0/0f/SN003b.pdf#page=4).
4. Bei abweichender Lagerung, Belastung oder Lastangriffshöhe Mcr extern ermitteln und manuell eingeben. Für EC3 und I/H unter Druck wird die wirksame Drillknicklänge LT benötigt. Automatisch gilt LT = Lb. Abweichende Werte erfordern die manuelle Eingabe. Die Option für durchgehende Seiten- und Drehhalterung erfordert einen eigenen Nachweis der Halterung. Eine Gabel nur an den Enden reicht dafür nicht aus.

### Berechnungsgrundlagen und Grenzen

- [EC3 § 6.3.3 und Anhang B](https://people.fsv.cvut.cz/machacek/PomuckyE/Eurocode-%281993-1-1%29.pdf#page=64) verwendet Verfahren 2 mit Cm = 1 als konservativer Annahme. Für [SIA 263-C3:2022 (50)](https://shop.sia.ch/e03c3242-7129-44d8-a2ad-a8b982367c1d/D/DownloadAnhang#page=3) werden beide Knickwiderstände mit ω = 1 geprüft. Die automatische Momentenverteilung beeinflusst den Faktor C1 für Mcr.
- Für I/H gilt Wpl in den Klassen 1 und 2, Wel in Klasse 3. Die Klassierung unter gleichmässigem Druck kann ungünstiger ausfallen als unter der tatsächlichen Biegung. Die Näherungen für It und Iw geschweisster I-Profile setzen dünnwandige Bleche voraus.
- My und Vz werden gemeinsam geprüft. Bei v > 0.5 wird der plastische Biegewiderstand reduziert. EC3 verwendet (6.30) und für die zusätzliche Interaktion mit N oder Mz eine konservative lineare Summe mit reduzierter Druckfläche und reduziertem Steg einschliesslich Ausrundungen. SIA verwendet (43) mit einer linearen Querschnittsinteraktion.
- Bei Vy, Kombination beider Schubrichtungen, Klasse 3 und Hohlprofilen wird die elastische Spannungshülle aus den Maximalbeträgen verwendet. Unter SIA gilt dies zusätzlich für Mz mit Vz und geschweisste I-Profile mit Vz. Eine Überschreitung der Hüllkurve kann eine genauere örtliche Prüfung erfordern.
- Bei rechteckigem RRW mit My ist für EC3 ein externes Mcr oder eine nachgewiesene durchgehende Halterung erforderlich, für SIA eine durchgehende Halterung. Für rundes ROR mit Druck und Biegung fehlen die EC3-Beiwerte in Tabelle B.1 der Ausgabe 2005. Im kombinierten Modus ist Flachstahl auf zentrischen Druck beschränkt. UPN und LNP sind ausgeschlossen.
- Äussere Torsionsmomente, Zug mit Biegung, kombinierte Klasse-4-Nachweise, weiterführende Schubbeulnachweise, örtliche Lasteinleitung und Biegetorsionsknicken unsymmetrischer Profile sind nicht abgedeckt. Die Software ist ein Prototyp. Die Nachweise wurden nicht vollständig anhand aller lizenzierten Normtexte und Nachträge validiert.

### Beispiele im Paket

Unter `examples` finden Sie zwölf Projekte mit je einem PDF pro Sprache. `Stabilitate-EC3.metal` zeigt ein HEA 200 mit Mcr = 261.08 kNm und einer massgebenden Ausnutzung von 88.17% um z. `Stabilitate-SIA.metal` zeigt die beiden Stabinteraktionen eines HEB 180 und die elastische Spannungshülle. `My-Vz-EC3.metal` und `My-Vz-SIA.metal` zeigen die Abminderung von My,Rd bei Vz = 183.2 kN unter identischen Eingaben.

## Erste Berechnung

1. Starten Sie `SteelDesignChecks.exe`. Über die Flaggen wechseln Sie zwischen Deutsch und Rumänisch. Die Norm wählen Sie unabhängig davon.
2. Öffnen Sie mit **Ctrl+O** das Beispiel `examples/HEA180-SIA.metal`. Das Profil HEA 180 aus S235 steht unter 640 kN zentrischem Druck. Die Knicklängen betragen 6 m um y und 1.5 m um z.
3. Ändern Sie nur die Knicklänge um z. Vergleichen Sie die Ausnutzungen beider Achsen. Welche Achse wird massgebend?
4. Speichern Sie eine Kopie mit **Ctrl+Shift+S**. **Ctrl+E** exportiert die aktive Berechnung offline als PDF.

Wählen Sie **Eurocode 3** (EN 1993-1-1:2005 und EN 1993-1-8:2005, ohne nationalen Anhang) oder **SIA 263:2013**. Prüfen Sie beim Wechsel die Bemessungswerte und die projektspezifischen Parameter.

## Welche Prüfung passt zum Fall?

Geben Sie Kräfte in kN, Momente in kNm, Knicklängen in m und Querschnittsabmessungen in mm ein. Verwenden Sie Beträge ohne Tausendertrennzeichen. Nur ψ darf negativ sein. Als Dezimaltrennzeichen gilt ausschliesslich der Punkt, etwa bei 3.50 m.

| Fall | Eingaben und Umfang |
| --- | --- |
| **Zentrischer Druck** | Normalkraft und Knicklängen je Achse für Querschnitt und Biegeknicken. Bei LNP gelten die Hauptachsen u und v. Bei LNP und UPN Torsion und Anschlussexzentrizität separat prüfen. |
| **Zentrischer Zug** | Zugkraft für das Fliessen des Bruttoquerschnitts. Löcher, Nettoquerschnitt und Anschlüsse separat prüfen. |
| **Querschnitt** | N, My, Mz und Vz am selben Schnitt aus derselben Lastkombination. Elastische Abschätzung für Flachstahl und doppelsymmetrische Profile der Klassen 1 bis 3. Stabstabilität separat prüfen. |
| **Biegedrillknicken** | My und das automatisch oder extern ermittelte ideale Biegedrillknickmoment Mcr für doppelsymmetrische I- und H-Profile der Klassen 1 bis 3. Mcr muss zur Lagerung, zur seitlichen Halterung und zum Momentenverlauf passen. |
| **Abscheren der Schrauben** | Gesamte Querkraft, Anzahl, Durchmesser, Festigkeitsklasse und Scherfugen. Die Kraft wird gleichmässig verteilt. Unter SIA ist Klasse 10.9 mit Scherfuge im Gewinde gesperrt. Lochleibung, Randabstände und Bleche separat prüfen. |
| **Doppelkehlnaht** | Zwei gleiche, gleichschenklige Kehlnähte bei 90°. Zentrische Kraft parallel zu den Nähten, wirksame Nahtdicke a und wirksame Länge **je Naht** eingeben. Unter SIA zusätzlich die Festigkeit des Schweisszusatzes prüfen. |

## Profile und eigene Abmessungen

Der Katalog umfasst **499 Profile**. Zu IPE, HEA und HEB kommen HEM, UPN, gleichschenklige Winkel LNP sowie warmgefertigte Hohlprofile RRW (quadratisch oder rechteckig) und ROR (rund) hinzu. Prüfen Sie bei ROR das Herstellverfahren anhand der Produktangaben.

- **PL · Blech / Flachstahl** bildet einen Stab mit freien Längsrändern ab. Die Dicke t beträgt 1 bis 40 mm, die Breite b mindestens t und höchstens 3000 mm. Randgestützte Platten sind ausgeschlossen.
- **I geschweisst** bildet einen symmetrischen Querschnitt aus drei Blechen ab. Geben Sie Gesamthöhe, Flanschbreite, Steg- und Flanschdicke ein. Die Schweissnähte sind gesondert nachzuweisen.

Die Kataloghinweise zu [Walzprofilen](data/SOURCES.md) und [zusätzlichen Profilreihen](data/EXTRA.md) dokumentieren die Berechnungen und Quellen von ArcelorMittal, Tata Steel und EN 10056-1.

## Ergebnisse und Projektdateien

**Die maximale Ausnutzung bezieht sich nur auf die angezeigten Teilnachweise.** Lesen Sie die Hinweise auch bei Werten unter 100 %. Bei «Berechnung gestoppt» fehlt ein Ergebnis für den gewählten Fall. Für Klasse 4 kann die Anwendung die wirksame Fläche nur in ausgewählten Eurocode-Druckfällen mit schlankem Steg ermitteln.

Mit **Ctrl+S** speichern Sie die Eingaben als `.metal`. Dateien der Formate 1 und 2 lassen sich öffnen. Beim Speichern wird Format 3 verwendet. Lassen Sie Annahmen, Anwendungsgrenzen und Ergebnisse vor der Verwendung in einem Bauprojekt fachlich und unabhängig prüfen.
