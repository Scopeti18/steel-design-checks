# Profile laminate la cald

Catalogul conține 25 de secțiuni nominale dublu simetrice. Sursa este catalogul **ArcelorMittal Europe – Long Products, Sections and Merchant Bars**, fișierul V2026-1. Paginile indicate sunt cele ale fișierului PDF.

| Serie | Dimensiuni, arie, masă | Momente de inerție |
| --- | --- | --- |
| IPE 140 și 160 | [p. 60](https://sections.arcelormittal.com/repository2/Sections/Sections_MB_ArcelorMittal_FR_EN_DE_V2026-1.pdf#page=60) | [p. 61](https://sections.arcelormittal.com/repository2/Sections/Sections_MB_ArcelorMittal_FR_EN_DE_V2026-1.pdf#page=61) |
| IPE 180–330 | [p. 58](https://sections.arcelormittal.com/repository2/Sections/Sections_MB_ArcelorMittal_FR_EN_DE_V2026-1.pdf#page=58) | [p. 59](https://sections.arcelormittal.com/repository2/Sections/Sections_MB_ArcelorMittal_FR_EN_DE_V2026-1.pdf#page=59) |
| HEA și HEB 160–200 | [p. 68](https://sections.arcelormittal.com/repository2/Sections/Sections_MB_ArcelorMittal_FR_EN_DE_V2026-1.pdf#page=68) | [p. 69](https://sections.arcelormittal.com/repository2/Sections/Sections_MB_ArcelorMittal_FR_EN_DE_V2026-1.pdf#page=69) |
| HEA și HEB 220–300 | [p. 66](https://sections.arcelormittal.com/repository2/Sections/Sections_MB_ArcelorMittal_FR_EN_DE_V2026-1.pdf#page=66) | [p. 67](https://sections.arcelormittal.com/repository2/Sections/Sections_MB_ArcelorMittal_FR_EN_DE_V2026-1.pdf#page=67) |

În aplicație, denumirile HEA 200 și HEB 200 corespund profilelor HE 200 A și HE 200 B din catalog. Numărul seriei poate fi diferit de înălțimea reală a secțiunii. De exemplu, HEA 200 are h = 190 mm.

## Coloanele din profiles.csv

Fișierul este codificat UTF-8, cu separator de câmp punct și virgulă și separator zecimal punct.

| Câmp | Semnificație | Unitate |
| --- | --- | --- |
| name | Denumirea profilului | — |
| h, b | Înălțimea totală și lățimea tălpii | mm |
| tw, tf | Grosimea inimii și grosimea tălpii | mm |
| r | Raza interioară de racordare a inimii cu talpa | mm |
| A | Aria brută | cm² |
| Iy | Moment de inerție față de axa centrală paralelă cu tălpile, axa tare | cm⁴ |
| Iz | Moment de inerție față de axa centrală paralelă cu inima, axa slabă | cm⁴ |
| mass | Masa nominală pe metru de profil | kg/m |

## Control și limite

La pregătirea datelor am recalculat independent aria și momentele de inerție ale celor 25 de secțiuni din dimensiunile lor, incluzând cele patru racordări circulare. Diferențele absolute față de catalog sunt sub 0.05 cm² pentru arie și sub 0.1% pentru fiecare moment de inerție. La o densitate de 7 850 kg/m³, diferența de masă este sub 0.13 kg/m. Fișierul păstrează precizia publicată de producător.

Datele descriu geometria nominală a secțiunii brute. Găurile, decupajele, coroziunea, toleranțele și reducerea la secțiunea eficace necesită tratament separat. Seria este o selecție din oferta producătorului. Înainte de proiectare, verifică desemnarea și proprietățile produsului efectiv utilizat.
