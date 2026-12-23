using System;

namespace SteelDesignChecks
{
    internal sealed partial class Assessment
    {
        private void Combined(Project p,Section s,CompressionResult c,double gamma)
        {
            var x=p.Extra;
            bool moments=x.My>0 || x.Mz>0;
            if(s.OpenAsymmetric)
            {
                Stop(T("LNP și UPN necesită verificarea excentricităților și a flambajului prin încovoiere-răsucire. Metoda combinată cere o secțiune dublu simetrică.",
                    "LNP und UPN erfordern Exzentrizitäts- und Biegedrillknicknachweise. Das kombinierte Verfahren setzt Doppelsymmetrie voraus."));
                return;
            }
            if(!moments && x.Vz==0 && p.Beam.Vy==0 && !s.IShape)
            {
                Scope+=T(" Numai compresiune centrică, flambaj prin încovoiere."," Nur zentrischer Druck, Biegeknicken.");
                return;
            }
            if(c.SectionClass==4)
            {
                Stop(T("Clasa 4 la compresiune uniformă. Pentru interacțiuni sunt necesare proprietăți eficace la încovoiere. Modulul de compresiune rămâne disponibil pentru cazurile acoperite.",
                    "Klasse 4 bei gleichmässigem Druck. Für die Interaktion fehlen die wirksamen Biegequerschnittswerte. Bei reinem Druck den entsprechenden Modus verwenden."));
                return;
            }
            if(s.Flat || (!p.Sia && s.Family=="ROR" && moments && p.N>0))
            {
                Stop(s.Flat ? T("Platbandă. Modul combinat acoperă numai compresiunea centrică. Pentru eforturi combinate este disponibilă estimarea elastică a secțiunii.",
                    "Flachstahl. Im kombinierten Modus ist nur zentrischer Druck abgedeckt. Für kombinierte Kräfte ist die elastische Querschnittsabschätzung verfügbar.") :
                    T("ROR. Tabelul B.1 din EC3:2005 nu furnizează factori de interacțiune pentru tuburi circulare.",
                    "ROR. Tabelle B.1 des EC3:2005 enthält keine Interaktionsbeiwerte für Kreisrohre."));
                return;
            }
            Scope+=T(" Maxime absolute din aceeași combinație. Fără moment de torsiune aplicat, distorsiune sau sarcini locale. Clasă la compresiune uniformă.",
                " Maximalbeträge derselben Kombination. Kein äusseres Torsionsmoment, keine Profilverformung oder lokalen Lasten. Klasse unter gleichmässigem Druck.");
            if(!Bending(p,s,c,gamma)) return;
            SectionActions(p,s,c,gamma);
            if(Blocked || !moments) return;
            if(!p.Sia && s.Family=="ROR") return; // Pure bending and shear, no CHS row in B.1.
            var y=c.Y;
            var z=c.Z;
            double ny=p.N/y.ResistanceKN, nz=p.N/z.ResistanceKN;
            double my=x.My/Mby, mz=x.Mz/MzRd;
            Topic(T("Stabilitatea barei","Stabstabilität"));
            Step("ny / nz","N / Nb,y,Rd   ·   N / Nb,z,Rd",Pair(ny,nz));
            Step("my / mz", (p.Sia?"My / MD,Rd":"My / Mb,Rd")+"   ·   Mz / Mz,Rd",Pair(my,mz));
            if(p.N>=Math.Min(y.CriticalKN,z.CriticalKN))
            {
                Alert=true;
                Summary=T("N ≥ Ncr","N ≥ Ncr");
                Notes+="\n"+T("N ≥ Ncr pe cel puțin o axă. Flambajul este determinant. Nu se evaluează interacțiunea peste limita Euler.",
                    "N ≥ Ncr um mindestens eine Achse. Knicken massgebend. Keine Interaktion jenseits der Eulerlast.");
                return;
            }
            if(p.Sia)
            {
                Reference+=" · § 5.1.9–10, 5.2.9 · SIA 263-C3:2022 (50)";
                Scope+=T(" Momente de ordinul I. Coeficienți ω = 1, fără reducere pentru gradient.",
                    " Momente erster Ordnung. ω = 1 ohne Abminderung für den Momentenverlauf.");
                var a=SiaInteraction.Calculate(p.N,y.ResistanceKN,z.ResistanceKN,y.CriticalKN,z.CriticalKN,my,mz,1,1,Mby<MyRd);
                Step("ωy,y / ωy,z / ωz","SIA 263-C3:2022   ·   (50)",Pair(a.WyY,a.WyZ)+" / "+F(a.Wz));
                Step("Dy / Dz","Di = 1 - N / Ncr,i",Pair(1-p.N/y.CriticalKN,1-p.N/z.CriticalKN));
                Step("ηy   ·   (50)","ny + ωy,y my / Dy + ωz mz / Dz",F(a.EtaY));
                Step("ηz   ·   (50)","nz + ωy,z my / Dy + ωz mz / Dz",F(a.EtaZ));
                Ratio("N + My + Mz · y",a.EtaY);
                Ratio("N + My + Mz · z",a.EtaZ);
            }
            else
            {
                Reference+=" · § 6.3.3 · "+T("Anexa B, metoda 2","Anhang B, Verfahren 2");
                if(ny>1 || nz>1)
                {
                    Notes+="\n"+T("N depășește rezistența la flambaj. Nu se extrapolează coeficienții k.",
                        "Knickwiderstand durch N überschritten. Keine Extrapolation der k-Beiwerte.");
                    return;
                }
                bool torsional=!p.Beam.Braced && (s.IShape || s.Family=="RRW" && s.H!=s.B);
                bool elastic=c.SectionClass>=3 || !s.IShape;
                var a=EcInteraction.Calculate(ny,nz,my,mz,y.Lambda,z.Lambda,1,1,1,torsional,elastic,s.IShape);
                Step("Cmy / Cmz / CmLT",T("Ipoteză conservatoare","Konservative Annahme"),"1 / 1 / 1");
                Step("uy / uz","ui = min(λ̄i, 1)",Pair(Math.Min(y.Lambda,1),Math.Min(z.Lambda,1)));
                Step("kyy   ·   B.1",elastic?"Cmy (1 + 0.6 uy ny)":"Cmy [1 + (uy - 0.2) ny]",F(a.Kyy));
                Step("kzz   ·   B.1",elastic?"Cmz (1 + 0.6 uz nz)":"Cmz [1 + (2 uz - 0.6) nz]",F(a.Kzz));
                Step("kyz   ·   B.1",elastic?"kzz":"0.6 kzz",F(a.Kyz));
                string kzy=elastic?"1 - 0.05 uz nz / (CmLT - 0.25)":"1 - 0.1 uz nz / (CmLT - 0.25)";
                if(!elastic && z.Lambda<0.4) kzy="min(0.6 + uz, "+kzy+")";
                Step(torsional?"kzy   ·   B.2":"kzy   ·   B.1",torsional?kzy:elastic?"0.8 kyy":"0.6 kyy",F(a.Kzy));
                Step("ηy   ·   (6.61)","ny + kyy my + kyz mz",F(a.EtaY));
                Step("ηz   ·   (6.62)","nz + kzy my + kzz mz",F(a.EtaZ));
                Ratio("N + My + Mz · y",a.EtaY);
                Ratio("N + My + Mz · z",a.EtaZ);
                Scope+=T(" Include efectele globale P–Δ în eforturile introduse, când sunt necesare. Confirmă metoda 2 în anexa națională.",
                    " Globale P–Δ-Effekte nötigenfalls in den Schnittgrössen berücksichtigen. Verfahren 2 gemäss nationalem Anhang bestätigen.");
            }
        }
    }
}
