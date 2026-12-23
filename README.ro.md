# Steel Design Checks pentru Windows · prototip 0.6

[English overview](README.md) · [Deutsch (Schweiz)](ANWENDUNG.md)

**[Descarcă versiunea pentru Windows](https://github.com/Scopeti18/steel-design-checks/releases/latest)**. Alege `SteelDesignChecks-Windows.zip` pentru aplicație, exemple și breviare sau `SteelDesignChecks.exe` pentru aplicația separată. Executabilul este nesemnat. Compară suma SHA-256 a fișierului descărcat cu cea din `SHA256SUMS.txt` de pe pagina versiunii.

Din codul sursă, deschide PowerShell în folderul proiectului și rulează `powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File .\build.ps1 -Package`. Extrage arhiva `dist\SteelDesignChecks-Windows.zip` și pornește `SteelDesignChecks.exe`.

Aplicația lucrează local, fără server, browser sau imprimantă virtuală. Introdu manual eforturile de calcul deja determinate. Analiza structurii și generarea combinațiilor nu fac parte din aplicație. Verificările sunt preliminare și trebuie controlate independent înainte de folosirea în proiectare.

## Rigidizări transversale

Modulul **Rigidizări** preia profilul și oțelul din **Elemente**. Orice schimbare a acestor două date se reflectă în ambele module. Poți deschide direct [un reazem HEA 200, EC3](examples/Rigidizari-EC3.metal) sau [o forță în câmp pe HEB 300, SIA](examples/Steifen-SIA.metal). Proiectele anterioare pornesc cu forța locală zero.

1. Alege un profil IPE, HEA, HEB, HEM sau I sudat și un reazem de capăt ori o forță în câmp. Introdu în kN reacțiunea sau forța locală de calcul FEd. Introdu lungimea de aplicare ss în lungul grinzii și, la capăt, distanța d de la axa încărcării până la marginea liberă. În SIA introdu și compresiunea longitudinală σx,Ed la racordul inimii, în MPa.
2. Pentru calcul, alege două plăci simetrice pe toată înălțimea liberă. **Potrivește la profil** propune dimensiuni geometrice. Verifică lățimea unei plăci bs măsurată de la fața inimii, grosimea ts, decupajul c la 45° și grosimea eficace a sudurii (a). În SIA verifică rezistența adaosului fuE. Trage de vedere pentru rotire și dă dublu clic pentru revenire. **F1** arată cazul de referință fără rigidizare.
3. Confirmă menținerea laterală a capetelor și factorul de lungime k. Valoarea inițială este 1. Introdu separat aportul de compresiune din forfecare ΔNEd, determinat în afara aplicației. Modelul include integral FEd + ΔNEd. Estimarea pentru inima fără rigidizare este separată de gradul de utilizare al perechii.
4. **Aplică grosimea** preia prima grosime întreagă între 3 și 40 mm care satisface verificările afișate, păstrând sudura și lățimea. Verifică disponibilitatea tablei și detaliile constructive. **Ctrl+S** salvează proiectul. **Ctrl+E** exportă breviarul modulului activ, inclusiv desenul schematic.

### Ipoteze și limite

- O forță centrică pe o singură talpă, contact ajustat, deplasare laterală și rotire locală împiedicate. Plăci izolate, din același oțel ca profilul, patru cordoane egale încărcate uniform. Pentru contact se consideră numai aria netă a celor două plăci. Calculul nu acoperă interacțiunile N–M–V, reazemul, rezistența tălpilor, sudurile la tălpi, întregul panou la forfecare, montanții de ancorare, oboseala sau focul. Pentru o placă unilaterală se afișează doar geometria și comparația cu inima fără plăci. Excentricitatea necesită un calcul separat.
- **Eurocod**. Referința fără rigidizare folosește tipul c la capăt sau tipul a cu panou lung în câmp, conform [EN 1993-1-5 §6](https://www.phd.eng.br/wp-content/uploads/2015/12/en.1993.1.5.2006.pdf#page=29) și [A1:2017](https://cdn.standards.iteh.ai/samples/62444/91211c5d6c764ee29874cdd1447ec014/SIST-EN-1993-1-5-2007-A1-2017.pdf#page=6). Se presupun distanțe suficiente până la alte rigidizări. Verificarea plăcilor folosește [§9](https://www.phd.eng.br/wp-content/uploads/2015/12/en.1993.1.5.2006.pdf#page=32), curba c, Lcr = k (h - 2tf), limita simplificată la răsucire din [comentariul JRC, figura 9.7](https://eurocodes.jrc.ec.europa.eu/sites/default/files/2021-12/EUR22898EN.pdf#page=136) și [EN 1993-1-8 §4.5 și §4.11](https://www.phd.eng.br/wp-content/uploads/2015/12/en.1993.1.8.2005-1.pdf#page=50).
- **SIA**. Model preliminar pentru [SIA 263:2013](https://shop.sia.ch/normenwerk/ingenieur/263_2013_d/D/Product) §4.6. Se consideră Lcr = k (h - tf), o bandă de inimă de 12tw la capăt sau 25tw în câmp și curba c ca ipoteză. Banda este limitată simetric la capăt în ambele normative. Verifică separat piesa de contact și sudurile conform [corecturii SIA](https://shop.sia.ch/2775b8ac-1bc4-4390-af2d-3b6498b65ab3/D/DownloadAnhang#page=2). Pentru comparația fără plăci, expresia de stabilitate a fost reconstituită din [ediția 2003](https://studylib.net/doc/28587182/62076197-sia-263) și comparată numeric cu [un exemplu pentru ediția 2013](https://structuralengineeringtools.com/en/buildings/design/steel/stiffener/transverse-web/). **Confirmă relația (15) în textul oficial din 2013 înainte de utilizare.**

## Ghidul vizual al deformărilor

Apasă **ⓘ** lângă **Verificare** sau tasta **F1** în modulele Elemente și Îmbinări. Ghidul pornește de la verificarea activă. Poți căuta în cele **32 de ilustrații** și fără diacritice. Încearcă „parghie”, „voalare” sau „P-Delta”.

**Profilul din proiect** apare când schema se aplică secțiunii selectate. Sunt disponibile IPE, HEA, HEB, HEM, UPN, LNP, RRW, ROR, platbande și secțiuni I sudate. Poți alege alt profil din lista de sus pentru a compara formele. Alegerea rămâne în ghid. Dacă fenomenul cere alt tip de secțiune, apare **Profil de exemplu**. La revenirea la o ilustrație compatibilă, ghidul restabilește selecția anterioară.

- Pentru un cornier LNP urmărește flambajul după axele principale u și v. La RRW și ROR compară formele de voalare locală. Pentru flambajul distorsional este ilustrat un profil C cu buze, ca în [exemplele UPT](https://www.ct.upt.ro/studenti/cursuri/dubina/Curs_metal_11.pdf#page=13).
- Compară torsiunea uniformă cu torsiunea cu deplanare împiedicată. Urmărește apoi plastificarea secțiunii, articulația plastică și efectul P–Δ. La plastificare, cursorul **Încărcare** pornește de la prima curgere.
- În **Îmbinări** poți urmări forfecarea șurubului cu unul sau două plane, după setarea din proiect, sudura dublă de colț, străpungerea tablei sub capul șurubului, presiunea pe gaură, ruperea secțiunii nete, ruperea în bloc și efectul de pârghie. Roșul evidențiază zonele critice.
- Apasă **Animație** și apoi **Pauză** pentru a opri imaginea în poziția dorită. Poți deplasa și manual cursorul **Deformare**. La stânga vezi forma inițială. La dreapta vezi deformarea amplificată.
- Bifează **Contur inițial** pentru a suprapune referința întreruptă. Săgețile portocalii arată sensul acțiunilor. Pentru bare vezi și o secțiune la mijloc sau o vedere laterală.
- Compară **Deversare** cu **Voalarea inimii** și **Voalarea tălpii**. Urmărește secțiunea întreagă și apoi peretele care se ondulează. Vezi și [cursul de construcții metalice al UPT](https://www.ct.upt.ro/studenti/cursuri/dubina/Curs_metal_11.pdf#page=14).
- Revino la proiect cu **Esc** sau **Închide**.

Ghidul funcționează local. Secțiunile sunt simplificate, iar grosimile mici și deformările sunt amplificate pentru vizibilitate. Schemele de îmbinare prezintă mecanisme idealizate. Animațiile nu determină deplasări, rezistențe sau moduri de cedare din eforturile proiectului. Verificările numerice și breviarul sunt independente de ghid.

## Stabilitate și interacțiuni într-un singur breviar

1. Deschide **Elemente → Stabilitate · N, My, Mz, V**. La pornire vezi un exemplu HEA 200. Din modul de secțiune poți trece direct la stabilitate cu butonul **Compresiune · verifică și stabilitatea**. Verifică toate câmpurile preluate, inclusiv Vy și lungimile.
2. Alege normativul și introdu N de compresiune în kN, Lcr,y și Lcr,z în m, My și Mz în kNm, Vz și Vy în kN. Pune 0 la eforturile absente. Folosește maximele absolute din **aceeași combinație de calcul**, inclusiv extremele dintre reazeme. Suprapunerea maximelor poate fi acoperitoare dacă apar în secțiuni diferite. Pentru EC3 include efectele globale de ordinul II când se cer. La SIA (50) folosește momentele de ordinul I. Nu combina rezultate din două norme.
3. Alege schema pentru **Mcr**. Pentru calcul automat introdu Lb în metri între furci. Pentru diagrama liniară introdu și ψ între -1 și 1. Acesta este singurul câmp care admite un semn minus. Folosește semnele momentelor interne, cu valoarea mai mică în modul la numărător. De exemplu, 80 și -40 kNm dau ψ = -0.5. Diagrama afectează C1 pentru Mcr. La interacțiunea de stabilitate se păstrează conservator Cm = 1 în EC3 și ω = 1 în SIA.
4. Compară verificările secțiunii, flambajul, deversarea și cele două interacțiuni pe y și z. **Ctrl+E** salvează datele, ipotezele, valorile intermediare, utilizările și limitele într-un singur PDF pentru combinația și normativul active. La „Calcul oprit” nu există o concluzie de rezistență. În caz de depășire verifică și notele despre formulele ieșite din domeniu.

| Proiect demonstrativ | Ce poți verifica |
| --- | --- |
| [Stabilitate EC3](examples/Stabilitate-EC3.metal) | HEA 200, S355, N = 420 kN, My = 42 kNm, Mz = 6 kNm. Mcr = 261.08 kNm. Interacțiunea z ajunge la 88.17%. |
| [Stabilitate SIA](examples/Stabilitate-SIA.metal) | HEB 180, S235. Cele două interacțiuni ale barei dau 55.34% și 58.63%. Anvelopa elastică a secțiunii ajunge la 66.79%. |
| [My–Vz EC3](examples/My-Vz-EC3.metal) și [My–Vz SIA](examples/My-Vz-SIA.metal) | Același HEB 180, N = 120 kN, My = 68.7 kNm, Vz = 183.2 kN. My,V,Rd scade de la 113.13 la 111.87 kNm în EC3 și de la 107.74 la 99.19 kNm în SIA. |

### Mcr și blocaje

Calculul automat este destinat barelor I/H prismatice dublu simetrice. Se presupun reazeme de tip furcă, deplanare liberă, sarcini prin centrul de forfecare și k = kw = 1. Sunt disponibile momentul constant, momentele de capăt cu variație liniară, sarcina uniformă și forța concentrată la mijloc. Ultimele două presupun momente nule la capete. Alege diagrama reală și verifică compatibilitatea cu eforturile. Aplicația nu rezolvă echilibrul grinzii. Vezi [C1, It, Iw și exemplul numeric](data/BEAM.md).

Pentru alte condiții introdu Mcr calculat separat. La compresiune EC3 pe I/H se cere și lungimea eficace LT pentru flambaj prin răsucire. În calculul automat LT = Lb. Dacă lungimile diferă, folosește introducerea manuală. Lcr,y și Lcr,z sunt independente. **Blocaj lateral și torsional continuu** presupune o stabilizare demonstrată pe toată lungimea. Nu alege această opțiune pentru simple reazeme la capete. La I sudat se folosesc aproximări pentru table subțiri. Înainte de folosire verifică aplicabilitatea aproximațiilor.

### Metode și limite ale calculului combinat

- Pentru I/H se folosesc Wpl în clasele 1 și 2 și Wel în clasa 3, cu clasificare conservatoare la compresiune uniformă. Poate rezulta clasa 4 chiar dacă încovoierea ar permite o clasă favorabilă. În acest caz combinația se oprește. Verificările de îmbinare, de introducere locală a forței și de rigidizare se fac separat.
- [EN 1993-1-1:2005, § 6.2](https://people.fsv.cvut.cz/machacek/PomuckyE/Eurocode-%281993-1-1%29.pdf#page=53) și [§ 6.3.3, metoda 2](https://people.fsv.cvut.cz/machacek/PomuckyE/Eurocode-%281993-1-1%29.pdf#page=64). La I/H plastic se folosesc (6.36)–(6.41) pentru N cu încovoiere biaxială. La Vz peste 50% se aplică (6.30) și, pentru N sau Mz, o sumă liniară după reducerea ariei axiale cu ρ Av,z și a contribuției inimii cu racordări la modulele plastice. Este o convenție conservatoare, inspirată de [explicația DIN](https://www.din.de/resource/blob/67888/efe31b5bf97dd1395db719e860e694fb/auslegungen-zu-din-en-1993-1-1-data.pdf#page=8). Pentru flambaj se verifică y, z și, pentru I/H libere la răsucire, modul torsional separat.
- [SIA 263-C3:2022, § 5.1.10.1 (50)](https://shop.sia.ch/e03c3242-7129-44d8-a2ad-a8b982367c1d/D/DownloadAnhang#page=3) se evaluează separat cu NKy,Rd și NKz,Rd. La secțiune se folosește o sumă liniară, cu reducerea contribuției inimii la My pentru v > 0.5 conform [relației (43)](https://fontana.ibk.ethz.ch/content/dam/ethz/special-interest/baug/ibk/steel-timber-and-composite/education/stahlbau1/hu3ein.pdf#page=5). La Mz și Vz simultane sau la I sudat cu Vz se adaugă o anvelopă elastică. Testul My–Vz pe HEB 180 reproduce utilizarea 0.781 în cazul separat N = 0, My = 77.5 kNm și Vz = 183.2 kN din [exemplul Bernmobil](https://www.bernmobil.ch/sites/default/files/2023-02/205_L10_33_221130_TB_GL_Verbau.pdf#page=53).
- Pentru Vy, forfecare biaxială, clasa 3 și tuburi se folosește o estimare elastică acoperitoare cu maximele σ și τ. Forfecarea la I/H se bazează pe fluxul VQ/I și pe Wpl/2 pentru momentul static. Nu se exploatează redistribuirea plastică în această anvelopă. O depășire a anvelopei poate necesita calcul local mai precis.
- RRW pătrat și ROR sunt tratate fără reducere pentru deversare. Pentru RRW dreptunghiular cu My se cere Mcr extern în EC3 sau blocaj continuu justificat. În SIA se cere blocaj continuu. ROR cu compresiune și momente în EC3 este exclus din metoda 2 a ediției 2005. La platbande modul combinat admite numai compresiune centrică. UPN și LNP rămân în afara metodei combinate.
- Acest modul acoperă eforturile introduse pentru bare prismatice fără goluri. Nu acoperă un moment de torsiune aplicat, flambajul prin încovoiere-răsucire al secțiunilor asimetrice, interacțiunea întindere–încovoiere, secțiuni eficace de clasa 4 cu momente, voalarea avansată la forfecare sau efectele locale de reazem. Confirmă independent ipotezele, clasa, limitele și anexa națională. Nu există o validare integrală a tuturor articolelor din cele două normative.

## Primul calcul pentru o platbandă comprimată

1. Extrage arhiva și deschide `SteelDesignChecks.exe` pe Windows cu .NET Framework 4.8. Pentru utilizare este suficient executabilul. Acesta nu are semnătură digitală.
2. Apasă **Deschide** și alege `examples/PL-100x10.metal`, sau selectează **Elemente → Compresiune centrică → Familie → Placă / platbandă**. Alege Eurocod 3 sau SIA 263.
3. Completează lățimea b și grosimea t în mm. Platbanda are lățimea pe orizontală și grosimea pe verticală. Axa y este paralelă cu lățimea. Pentru b > t, inerția Iy este cea mică. Introdu NEd pozitiv în kN și lungimile efective de flambaj în m pentru fiecare axă.
4. Verifică ipotezele și compară utilizările pentru secțiune, flambaj y și flambaj z. Exemplul are b = 100 mm, t = 10 mm, S235, NEd = 24 kN, Lcr,y = 0.5 m și Lcr,z = 1 m. Cu SIA 263, utilizarea maximă din exemplu este 47.6% la flambaj pe axa y. Valorile sunt demonstrative.
5. Alege limba prin steagul României sau al Elveției. **Exportă breviar PDF** salvează direct o fișă A4 cu datele, formulele, rezultatele și limitările calculului activ. Schimbarea limbii nu schimbă normativul, eforturile sau numele proiectului. Schimbarea normativului păstrează eforturile. Verifică dacă acestea sunt potrivite pentru baza de calcul aleasă.

**Singurul separator zecimal este punctul**, de exemplu `3.5`. Omite separatorii de mii și unitățile. Numai ψ admite valori negative. Sunt permise până la 6 zecimale, eforturi de la 0 la 1000000 în unitatea afișată și lungimi de flambaj pozitive de cel mult 1000 m. Acestea sunt limite de introducere, nu limite normative. Tasta zecimală de pe blocul numeric introduce un punct indiferent de setările regionale Windows.

| Comandă | Taste |
|---|---|
| Ghid vizual | F1 |
| Proiect nou | Ctrl+N |
| Deschide | Ctrl+O |
| Salvează | Ctrl+S |
| Salvează o copie | Ctrl+Shift+S |
| Exportă direct în PDF | Ctrl+E |

Proiectele păstrează câte un set de date pentru element și pentru îmbinări. N, My și celelalte câmpuri comune sunt reutilizate între verificările unui element. Aplicația citește fișierele `.metal` din formatele 1 și 2 și salvează în formatul 3. Păstrează o copie pentru versiunile mai vechi. Preferința de limbă se reține la închiderea normală în `%LOCALAPPDATA%\SteelDesignChecks\language.txt` dacă Windows permite scrierea.

## Secțiuni

- **499 de profile de catalog**. Cele 25 de profile IPE, HEA, HEB sunt completate cu 12 HEM, 294 RRW, 113 ROR, 37 LNP cu aripi egale și 18 UPN. La RRW se selectează h × b, iar la ROR diametrul exterior. Selectează apoi profilul cu grosimea dorită. Ambele serii tubulare sunt finisate la cald. Verifică procedeul de fabricație, proprietățile și materialul produsului real. Datele sunt documentate în [catalogul inițial](data/SOURCES.md) și [seriile noi](data/EXTRA.md).
- **Placă / platbandă**. Dreptunghi plin, cu 1 ≤ t ≤ 40 mm și t ≤ b ≤ 3000 mm. Se consideră o bară izolată cu ambele margini longitudinale libere. O placă rezemată sau rigidizată pe contur necesită alt model de voalare.
- **I sudat**. Secțiune dublu simetrică idealizată, fără aportul cordoanelor. Se introduc h, b, tw și tf în mm, cu h > 2tf, b > tw, h ≤ 3000, b ≤ 1500 și grosimi între 3 și 40. Verifică separat legăturile dintre table.

## Ce verifică aplicația

| Calcul | Domeniu și limite |
|---|---|
| Compresiune centrică | Secțiune fără goluri și flambaj prin încovoiere, cu lungimi introduse independent. Pentru SIA se consideră element principal fără oboseală și λ ≤ 200. La LNP se folosesc axele principale u/v pentru un cornier izolat. La UPN și LNP se verifică separat răsucirea, încovoierea-răsucirea și excentricitățile de prindere. |
| Stabilitate locală | Clasificare în compresiune uniformă pentru pereții subțiri. Clasa 4 este tratată numai la compresiune Eurocod, pentru profile I/H laminate cu inimă zveltă și tălpi în clasele 1–3. Se folosește aria eficace simetrică și inerția brută la Euler. Celelalte cazuri de clasă 4 opresc calculul. |
| Întindere centrică | Curgerea secțiunii brute. Rămân de verificat găurile, ruperea secțiunii nete și prinderile. |
| Secțiune · N, My, Mz, Vz | Estimare elastică pe platbande și secțiuni dublu simetrice în clasele 1–3 la compresiune uniformă. Se introduc modulele eforturilor aceleiași combinații în aceeași secțiune. Pentru solicitare simplă setează celelalte câmpuri la 0. Se cumulează conservator maximele tensiunilor. La forfecare se folosește 1.5 V/A la dreptunghi și o majorare prin Q ≤ A h / 4 pentru celelalte secțiuni. Verifică separat stabilitatea barei, torsiunea, voalarea la forfecare și interacțiunile normative. |
| Deversare | My pentru I/H dublu simetrice din clasele 1–3, cu Mcr automat sau extern. Condițiile sunt descrise mai sus. |
| Șuruburi | Forfecare pe șurub, sub forță centrică distribuită uniform. Șuruburi identice, nepretensionate, clase 8.8 și 10.9, găuri normale, fără adaosuri, îmbinare scurtă. Unul sau două plane identice. În SIA, clasa 10.9 pe filet rămâne blocată deoarece [OpenOHL](https://openohl.ch/docs/theory/sia263.html) și [Structural Engineering Tools](https://structuralengineeringtools.com/en/buildings/design/steel/connection/bolt/non-preloaded/) prezintă valori diferite. |
| Sudură dublă de colț | Două cordoane egale cu catete egale la 90°, încărcare centrică paralelă. Introdu grosimea gâtului a, lungimea eficace a unui cordon, forța totală și materialul piesei mai slabe. Pentru SIA confirmă rezistența metalului de adaos fuE. Se verifică gâtul și, pentru SIA, contactul idealizat. Limite ale prototipului 3 ≤ a ≤ 40 mm și max(30 mm, 6a) ≤ leff ≤ 150a. |

**Un procent sub 100% acoperă numai verificarea afișată.** Calculele se fac înainte de rotunjire. Verificarea integrală a îmbinărilor necesită și evaluarea plăcilor, a distanțelor, a presiunii pe găuri, a ruperii în bloc, a tracțiunii, a excentricității și a altor moduri de cedare aplicabile. Incendiul, seismul, oboseala și deformațiile nu sunt incluse.

## Referințe suplimentare

Pentru aria eficace a inimii se folosește [EN 1993-1-5, § 4.4](https://eurocodes.jrc.ec.europa.eu/sites/default/files/2021-12/EUR22898EN.pdf). Pentru alegerea curbelor și deversare vezi [EN 1993-1-1, tabelele 6.2 și 6.4](https://people.fsv.cvut.cz/machacek/PomuckyE/Eurocode-%281993-1-1%29.pdf#page=58) și [corecturile SIA](https://shop.sia.ch/8d202d42-4595-4cdb-bfa0-9057e5df83c2/D/DownloadAnhang#page=2). Pentru suduri vezi [EN 1993-1-8, § 4.5](https://www.phd.eng.br/wp-content/uploads/2015/12/en.1993.1.8.2005-1.pdf#page=46) și [referința tehnică pentru SIA 263, § 6.3.2.2](https://openohl.ch/docs/theory/joint-plates.html).

## Ediții și ipoteze

- **Eurocod 3, generația I**. Pentru elemente se folosesc EN 1993-1-1:2005, tabelele 3.1, 5.2 și 6.1–6.4, articole din capitolele 6.2 și 6.3 și anexa B. Pentru șuruburi se folosește EN 1993-1-8:2005, tabelul 3.4. Valorile de pornire sunt γM0 = γM1 = 1.00 și γM2 = 1.25. Nu este implementată o anexă națională și nici generația a doua. Confirmă [parametrii naționali aplicabili](https://eurocodes.jrc.ec.europa.eu/en-eurocodes-implementation/nationally-determined-parameters). Vezi și materialele JRC pentru [bare](https://eurocodes.jrc.ec.europa.eu/sites/default/files/2022-06/05_Eurocodes_Steel_Workshop_SIMOES.pdf) și [șuruburi](https://eurocodes.jrc.ec.europa.eu/sites/default/files/2022-06/06_Eurocodes_Steel_Workshop_WALD.pdf#page=16), respectiv [datele filetului metric](https://eurocodeapplied.com/design/en1993/bolt-design-properties).
- **[SIA 263:2013](https://shop.sia.ch/normenwerk/ingenieur/263_2013_d/D/Product)**. Se folosesc γM1 = 1.05 și γM2 = 1.25. Se folosesc numai ipotezele de mai sus. Consultă [SZS pentru coeficienți](https://shop.szs.ch/CustomUpload/374O357O340O370O356O369O350O338O371O352O359O363O353O352O372O345O356O365O371O369O372O364O338O354O359O374O356O360O377O/SZS_SwissAnnex_Structural_basics.pdf#page=18), [Metaltec Suisse pentru oțeluri](https://www.metaltecsuisse.ch/fileadmin/Suisse/AM_Suisse/Medien/web/pdf/metaltecsuisse/technik/normen/en1090/18_tabellen_exkurs_zu_stahlfestigkeiten_d.pdf) și [ETH Zürich pentru flambaj](https://ethz.ch/content/dam/ethz/special-interest/baug/ibk/steel-timber-and-composite/education/stahlbau1/02_SBI_FS16_H%C3%9C4_Einf%C3%BChrung.pdf#page=7). Pentru profilele IPE se propun curbele a/b conform [sintezei didactice de la p. 3](https://tragwerk-und-statik.de/dokument/Tabellen-ETHZ-Stahlbau-I-III-GUT_1708953346_10682.pdf#page=3). Verifică selecția în figura 7 din SIA 263.
- Implementarea folosește documentație publică și exemple tehnice. Nu s-a făcut o verificare integrală pe textele licențiate, inclusiv toate amendamentele și corecturile. Edițiile sunt ipoteze ale prototipului. Confirmă edițiile, parametrii, condițiile de aplicare, valorile materialelor și detaliile fiecărui proiect.

## Exemple și reproducere

Pachetul include 12 proiecte și 24 de PDF-uri, câte unul în fiecare limbă pentru fiecare exemplu. Pentru flambajul HEA 260, [exemplul JRC](https://eurocodes.jrc.ec.europa.eu/sites/default/files/2022-06/EN1993_6_Mueller.pdf#page=65) folosește Iz = 3668 cm⁴ față de 3667 cm⁴ în catalog. La HEA 180, [exemplul de comparație SIA](https://structuralengineeringtools.com/en/buildings/design/steel/compression/rolled/) folosește proprietățile calculate din geometrie în locul proprietăților de catalog rotunjite. Testele verifică separat aceste diferențe.

Din folderul surselor, în PowerShell pe Windows rulează `.\build.ps1 -Test` pentru compilare și verificări sau `.\build.ps1 -Package` pentru a reproduce și testa arhiva portabilă. Exportul PDF este implementat în C# și încorporează local glifele necesare din Arial. Nu se descarcă pachete. Fișierele finale sunt `dist\SteelDesignChecks.exe` și `dist\SteelDesignChecks-Windows.zip`.
