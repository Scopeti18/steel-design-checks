# Momentul critic elastic la deversare

Calculul automat furnizează **Mcr în kNm**, pentru încovoiere în jurul axei tari y. Mcr este o valoare critică elastică. Rezistența de calcul la deversare se determină separat.

## Când se aplică

- Grinda este dreaptă și prismatică, cu profil I sau H dublu simetric. L este distanța dintre cele două reazeme de tip furcă, în metri la introducere.
- Reazemele împiedică deplasarea laterală și rotirea în jurul axei longitudinale. Rotirea în plan și deplanarea sunt libere. Coeficienții k și kw sunt 1.
- Încărcările transversale acționează prin centrul de forfecare, cu zg = 0. Forța aplicată pe talpa superioară sau inferioară poate da alt rezultat.
- Se alege **un singur** caz din tabel. Pentru alte rezemări, înălțimi de aplicare, combinații de momente de capăt și încărcări transversale sau alte diagrame, Mcr trebuie determinat separat.

| Diagrama momentelor | Parametru | C1 |
| --- | --- | ---: |
| Moment constant | ψ = 1 | 1.000 |
| Liniară, numai momente la capete | −1 ≤ ψ ≤ 1 | Tabelul 3.1 |
| Sarcină uniform distribuită pe întreaga deschidere, grindă simplu rezemată | Momente nule la capete | 1.127 |
| Forță concentrată la mijlocul deschiderii, grindă simplu rezemată | Momente nule la capete | 1.348 |

Pentru diagrama liniară, ψ se obține împărțind ordonata de capăt mai mică în modul la cea mai mare în modul, păstrând semnele din diagrama de momente. De exemplu, pentru +80 și −40 kNm rezultă ψ = −0.5 și C1 = 2.33. Momentul de calcul se compară cu rezistența la deversare redusă în funcție de Mcr. Aici momentul de calcul este 80 kNm. Dacă ambele momente sunt nule, raportul este nedefinit.

Valorile provin din [NCCI SN003b-EN-EU, tabelele 3.1 și 3.2, pp. 5–6](https://steelconstruction.info/upload/Wiki-Files/0/0f/SN003b.pdf#page=5). Programul interpolează liniar între punctele tabelului 3.1. Aceasta este o aproximare a aplicației. La ψ = −0.75 și −1 valorile sunt 2.57 și 2.55, în această ordine.

## Calcul și unități

Forma echivalentă a [relației (3) din NCCI SN003b-EN-EU, p. 4](https://steelconstruction.info/upload/Wiki-Files/0/0f/SN003b.pdf#page=4) folosește L în mm, E și G în N/mm².

```text
Ncr,z = π² E Iz / L²                                 [N]
Mcr   = C1 Ncr,z √(Iw / Iz + G It / Ncr,z) / 10⁶     [kNm]
```

Aplicația folosește E = 210 000 și [valoarea rotunjită G = 81 000 N/mm²](https://steelconstruction.info/topics/design/steel-material-properties/). [NCCI, p. 2](https://steelconstruction.info/upload/Wiki-Files/0/0f/SN003b.pdf#page=2) indică G = 80 770 N/mm², deci un exemplu calculat cu acea valoare poate diferi ușor. Aceeași estimare mecanică este folosită indiferent de normativul de rezistență selectat.

## Proprietățile secțiunilor

`beam.csv` completează datele celor 37 de profile laminate. Coloanele It, Iw, WplY și WplZ au unitățile din catalog, respectiv cm⁴, 10³ cm⁶, cm³ și cm³. La import, factorii sunt 10⁴, 10⁹, 10³ și 10³ pentru conversia în mm⁴, mm⁶, mm³ și mm³. Iz este inerția geometrică în jurul axei slabe și provine din catalogul [IPE, HEA și HEB](SOURCES.md) sau din [catalogul suplimentar pentru HEM](EXTRA.md).

| Serie | ArcelorMittal Europe, *Sections and Merchant Bars*, V2026-1 |
| --- | --- |
| IPE 140 și 160 | [p. 61](https://sections.arcelormittal.com/repository2/Sections/Sections_MB_ArcelorMittal_FR_EN_DE_V2026-1.pdf#page=61) |
| IPE 180–330 | [p. 59](https://sections.arcelormittal.com/repository2/Sections/Sections_MB_ArcelorMittal_FR_EN_DE_V2026-1.pdf#page=59) |
| HEA, HEB și HEM până la 200 | [p. 69](https://sections.arcelormittal.com/repository2/Sections/Sections_MB_ArcelorMittal_FR_EN_DE_V2026-1.pdf#page=69) |
| HEA, HEB și HEM de la 220 | [p. 67](https://sections.arcelormittal.com/repository2/Sections/Sections_MB_ArcelorMittal_FR_EN_DE_V2026-1.pdf#page=67) |

Pentru profilul I sudat se consideră trei dreptunghiuri, cu două tălpi identice și fără aportul sudurilor. Se folosesc [aproximarea pentru torsiune Saint-Venant la secțiuni deschise cu pereți subțiri, FHWA, relația (3)](https://rosap.ntl.bts.gov/view/dot/49752/dot_49752_DS1.pdf#page=16) și [relația (4) din NCCI](https://steelconstruction.info/upload/Wiki-Files/0/0f/SN003b.pdf#page=4). Validitatea ipotezei de pereți subțiri trebuie confirmată pentru dimensiunile alese. Modulele plastice rezultă din momentele statice ale celor două jumătăți ale secțiunii.

```text
hw    = h − 2 tf
It    ≈ (2 b tf³ + hw tw³) / 3
Iw    ≈ Iz (h − tf)² / 4
Wpl,y = b tf (h − tf) + tw hw² / 4
Wpl,z = tf b² / 2 + hw tw² / 4
```

## Exemplu numeric de control

Pentru IPE 200 și L = 4 m, Iz = 1 423 000 mm⁴, It = 69 150 mm⁴ și Iw = 12 980 000 000 mm⁶. Rezultă Ncr,z = 184 333.368 N și radicalul din formula Mcr este 198.7651 mm.

| Distribuție | Mcr în kNm |
| --- | ---: |
| Moment constant | 36.6390 |
| Moment liniar, ψ = 0 | 64.8511 |
| Sarcină uniform distribuită | 41.2922 |
| Forță la mijloc | 49.3894 |

Aceste rezultate au fost recalculate separat pentru testele numerice cu expresia echivalentă `C1 (π/L) √[E Iz (G It + π² E Iw / L²)] / 10⁶`. Ele verifică aritmetica și conversiile în ipotezele de mai sus.
