# Catalog suplimentar de profile

`extra.csv` conține 474 de secțiuni brute nominale. Fiecare denumire identifică o singură geometrie. Gama din catalog reprezintă o selecție. Verifică seria, procedeul de fabricație, calitatea oțelului și dimensiunile produsului efectiv comandat.

| Serie | Secțiune | Selecție | Număr |
| --- | --- | --- | ---: |
| HEM | Profil H greu laminat, seria HE M | 100–320 | 12 |
| RRW | Tub pătrat finisat la cald | 40 × 40–400 × 400 mm | 109 |
| RRW | Tub dreptunghiular finisat la cald | 50 × 30–500 × 300 mm | 185 |
| ROR | Tub circular finisat la cald în selecția de față | Diametru exterior 21.3–508 mm | 113 |
| LNP | Cornier laminat cu aripi egale | 30 × 30–200 × 200 mm | 37 |
| UPN | Profil U laminat cu fețele interioare ale tălpilor înclinate | 50–400 | 18 |

## Nomenclatură și surse

Denumirile elvețiene sunt documentate în [tabelele SZS C5, p. 112](https://www.btscm.fr/dicocm/G/SZS_Konstruktionstabellen_1__1_.pdf#page=112) și în [catalogul furnizorului elvețian Veuthey](https://www.veuthey.com/produits-siderurgiques/tubes-de-charpentes-rrw-rrk/). RRW desemnează profile tubulare pătrate sau dreptunghiulare finisate la cald. RRK este seria formată la rece și are alte raze nominale. La ROR, procedeul trebuie identificat separat, conform [SZS C5, p. 13](https://www.btscm.fr/dicocm/G/SZS_Konstruktionstabellen_1__1_.pdf#page=13). Seria UPN apare în tabelele elvețiene mai vechi și sub denumirea UNP.

| Date | Referință |
| --- | --- |
| HEM, dimensiuni și proprietăți statice | [ArcelorMittal Europe, Sections and Merchant Bars, V2026-1, PDF pp. 66–69](https://sections.arcelormittal.com/repository2/Sections/Sections_MB_ArcelorMittal_FR_EN_DE_V2026-1.pdf#page=66) |
| UPN, dimensiuni și proprietăți statice | [ArcelorMittal Europe, PDF pp. 108–109](https://sections.arcelormittal.com/repository2/Sections/Sections_MB_ArcelorMittal_FR_EN_DE_V2026-1.pdf#page=108) |
| LNP, aripi de 30–110 mm | [SIST EN 10056-1:2017, tabelul pentru corniere cu aripi egale, previzualizare publică](https://preview.sist.si/sist-preview/39755/0657aceb486b4229b5f56a363891638a/SIST-EN-10056-1-2017.pdf#page=8) |
| LNP, aripi de 130–200 mm | [ArcelorMittal Europe, PDF pp. 112–115](https://sections.arcelormittal.com/repository2/Sections/Sections_MB_ArcelorMittal_FR_EN_DE_V2026-1.pdf#page=112) |
| ROR și RRW, dimensiuni și verificarea proprietăților calculate | [Tata Steel Celsius 355, EN 10210 S355J2H, pp. 10–16, extras găzduit de Instituto Superior Técnico](https://fenix.tecnico.ulisboa.pt/downloadFile/2815368242417113/PERFIS%20-%20%20tubulares%20CHS%2C%20SHS%20e%20RHS.pdf) |
| Razele nominale ale tuburilor pătrate și dreptunghiulare | [SCI P201, § 3.3.1](https://nevzat-simsek.com.tr/wp-content/uploads/2023/07/CELIK-YAPILAR-EL-KITABI.pdf#page=125) |

## Unități și convenții

Fișierul UTF-8 folosește separatorul de câmp punct și virgulă și separatorul zecimal punct. La tuburi și corniere, sufixul denumirii precizează dimensiunile exterioare și grosimea în mm, de exemplu `RRW 120x80x6.3` și `ROR 88.9x4`.

- `h` și `b` sunt înălțimea și lățimea exterioară în mm. Pentru ROR, ambele reprezintă diametrul exterior.
- `tw` și `tf` sunt grosimile inimii și tălpii în mm. La UPN, `tf` reprezintă grosimea nominală a tălpii cu secțiune variabilă. La tuburi și corniere, ambele câmpuri conțin grosimea nominală a peretelui sau aripii.
- `r` este raza interioară la HEM, UPN și LNP, raza exterioară de colț la RRW, respectiv 0 la ROR, în mm.
- `A` este aria brută în cm². `mass` este masa liniară în kg/m.
- `Iy` și `Iz` sunt momente de inerție centrale în cm⁴. Pentru HEM, UPN și RRW, axa y este paralelă cu lățimea b. La corniere, cele două axe sunt paralele cu aripile. Axele principale ale cornierului cu aripi egale sunt rotite cu 45° față de acestea.
- `iMin` la LNP este raza minimă de girație în mm, preluată din coloana iᵥ în cm și înmulțită cu 10. Pentru celelalte serii, 0 marchează un câmp neutilizat.

## Metodă și limite

Pentru ROR și RRW, aria, inerțiile și masa au fost calculate geometric și rotunjite la cinci cifre semnificative. La ROR s-a folosit diferența dintre două discuri concentrice. La RRW s-a scăzut dreptunghiul interior rotunjit din cel exterior, folosind razele nominale de 1.5t la exterior și 1.0t la interior. Densitatea de calcul este 7 850 kg/m³. Fiecare pereche de dimensiuni și grosime inclusă a fost verificată în catalogul Celsius 355. Diferențele relative pentru arie, masă și cele două inerții față de valorile publicate rotunjit sunt sub 0.5%.

La HEM, UPN și LNP, fișierul păstrează rotunjirile din tabelele citate. Pentru LNP s-au controlat separat aria, inerțiile și raza principală minimă folosind o geometrie cu racordare interioară și extremități rotunjite. În întregul fișier, raportul dintre masa liniară și masa dedusă din aria brută la 7 850 kg/m³ diferă de 1 cu mai puțin de 1%.

Prezența profilului în bibliotecă descrie geometria disponibilă. Domeniul verificărilor de rezistență și stabilitate depinde de modelul de calcul, secțiune, material, reazeme și normativ. Pentru corniere și profile U, datele din acest fișier nu sunt suficiente pentru evaluarea completă a flambajului prin încovoiere-răsucire, a excentricității prinderii sau a efectelor de torsiune.
