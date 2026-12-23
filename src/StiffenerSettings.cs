using System;
using System.Runtime.Serialization;

namespace SteelDesignChecks
{
    [DataContract]
    internal sealed class StiffenerSettings
    {
        [DataMember(IsRequired=true)] public bool Support=true;
        [DataMember(IsRequired=true)] public bool Both=true;
        [DataMember(IsRequired=true)] public double Force=0;
        [DataMember(IsRequired=true)] public double Bearing=60;
        [DataMember(IsRequired=true)] public double Edge=50;
        [DataMember(IsRequired=true)] public double Stress=0;
        [DataMember(IsRequired=true)] public double Width=75;
        [DataMember(IsRequired=true)] public double Thickness=10;
        [DataMember(IsRequired=true)] public double Cut=20;
        [DataMember(IsRequired=true)] public double Throat=4;
        [DataMember(IsRequired=true)] public double Filler=510;
        [DataMember(IsRequired=true)] public double K=1;
        [DataMember(IsRequired=true)] public double Additional=0;

        public double[] Values
        {
            get { return new[]{Force,Bearing,Edge,Stress,Width,Thickness,Cut,Throat,Filler,K,Additional}; }
            set
            {
                Force=value[0]; Bearing=value[1]; Edge=value[2]; Stress=value[3]; Width=value[4];
                Thickness=value[5]; Cut=value[6]; Throat=value[7]; Filler=value[8]; K=value[9]; Additional=value[10];
            }
        }
        public string Title { get { return Support ? L.T("Rigidizare la reazem","Auflagersteife") :
            L.T("Rigidizare sub forță concentrată","Steife unter Einzellast"); } }
        public double PlateMass(Section s)
        {
            return (Both?2:1)*Thickness*(Width*(s.H-2*s.Tf)-Cut*Cut)*7.85e-6;
        }
        public string GeometryIssue(Section s)
        {
            if(!s.IShape) return L.T("Alege IPE, HEA, HEB, HEM sau I sudat. Profilul curent nu are geometria I necesară.",
                "IPE, HEA, HEB, HEM oder geschweisstes I-Profil wählen. Der gewählte Querschnitt ist kein I-Profil.");
            double hw=s.H-2*s.Tf, limit=(s.B-s.Tw)/2;
            if(s.Tw>40 || s.Tf>40)
                return L.T("Modelul acoperă grosimi de cel mult 40 mm.","Das Modell gilt für Dicken bis 40 mm.");
            if(Width<=0 || Width>limit) return L.T("Lățimea bs trebuie să fie pozitivă și cel mult ","Die Breite bs muss positiv sein und darf höchstens ")+
                L.F(limit,"0.######")+L.T(" mm pentru acest profil."," mm betragen.");
            if(Thickness<3 || Thickness>40 || Thickness>Width)
                return L.T("Alege 3 ≤ ts ≤ 40 mm și ts ≤ bs.","Es gilt 3 ≤ ts ≤ 40 mm und ts ≤ bs.");
            if(Cut<s.R || Cut>=Width || 2*Cut>=hw)
                return L.T("Decupajul c trebuie să acopere racordarea r = ","Der Ausschnitt c muss die Ausrundung r = ")+L.F(s.R)+
                    L.T(" mm și să rămână sub bs și hw/2."," mm freihalten. Es gilt c < bs und c < hw/2.");
            if(Throat<3 || Throat>Math.Min(Thickness,s.Tw))
                return L.T("Alege grosimea sudurii între 3 mm și min(ts, tw) = ","Nahtdicke von 3 mm bis min(ts, tw) = ")+L.F(Math.Min(Thickness,s.Tw))+" mm.";
            if(hw-2*Cut-2*Throat<Math.Max(30,6*Throat))
                return L.T("Cordon prea scurt după decupaje. Este necesar leff ≥ max(30 mm, 6a).",
                    "Naht nach Abzug der Ausschnitte zu kurz. Erforderlich ist leff ≥ max(30 mm, 6a).");
            return null;
        }
    }
}
