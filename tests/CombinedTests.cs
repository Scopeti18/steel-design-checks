using System;
using System.IO;
using System.Linq;

namespace SteelDesignChecks
{
    internal static class CombinedTests
    {
        private static int count;
        private static void Expect(bool valid,string label)
        {
            if(!valid) throw new Exception("Combined: "+label);
            count++;
        }
        private static void Near(double actual,double reference,double tol,string label)
        {
            Expect(Math.Abs(actual-reference)<=tol,label+" = "+actual+" expected "+reference);
        }
        private static double U(Assessment a,string key)
        {
            return a.Checks.Single(r=>r.Name==key).Ratio;
        }
        public static void Run()
        {
            var ec=Project.Read("examples/Stabilitate-EC3.metal");
            var sia=Project.Read("examples/Stabilitate-SIA.metal");
            var a=Assessment.For(ec);
            Near(a.Mcr,261.0796,0.0001,"EC3 Mcr");
            Near(a.Mby,124.3212,0.0001,"EC3 MbRd");
            Near(U(a,"N + My + Mz · y"),0.7246,0.00006,"EC3 y");
            Near(U(a,"N + My + Mz · z"),0.8817,0.00006,"EC3 z");
            Near(a.MyRd,429400*355.0/1e6,1e-10,"class 2 Wpl");
            Near(a.VzRd,1805*355/Math.Sqrt(3)/1000,1e-9,"VzRd EC3");
            double half=a.VzRd*0.5;
            ec.Extra.Vz=Math.Floor(half*1e6)/1e6;
            Near(Assessment.For(ec).MvRd,a.MyRd,1e-9,"low shear");
            ec.Extra.Vz=Math.Round(1.5*half,6);
            a=Assessment.For(ec);
            Near(a.ShearReduction,0.25,1e-7,"EC3 rho");
            Near(a.MvRd,152.437-0.25*170*170*6.5*355/4e6,1e-6,"EC3 6.30");
            Expect(U(a,"N + My + Mz + Vz")>0,"6.2.10");
            ec.Extra.Vz=370;
            a=Assessment.For(ec);
            Expect(a.Alert && !a.Blocked && U(a,"Vz")>1 && a.Notes.Contains("Vz depășește"),"Vz > Vpl");
            ec.Extra.Vz=0;
            ec.Beam.Vy=17.5;
            a=Assessment.For(ec);
            Expect(U(a,"Mz + Vy · σeq")>0 && U(a,"N + My + Mz + V · σeq")>U(a,"Vy"),"combined shear");
            ec.Beam.Method=2; ec.Beam.Psi=-0.5;
            ec.Save("build/beam-v3.metal");
            var reread=Project.Read("build/beam-v3.metal");
            Expect(reread.Version==3 && reread.Beam.Psi==-0.5 && reread.Beam.Vy==17.5 && reread.Beam.Lb==4 && reread.Beam.Method==2,"beam file");
            Near(Assessment.For(reread).Mcr,261.0796*2.33/1.127,0.0002,"linear diagram");
            Expect(Project.Read("examples/PL-100x10.metal").Beam.Method==0 && Project.Read("examples/HEA260-EC3.metal").Version==3,"old files");
            ec.Beam.Method=0;
            Expect(Assessment.For(ec).Blocked,"manual Mcr missing");
            ec.Extra.Mcr=220;
            Near(Assessment.For(ec).Mcr,220,0,"manual Mcr");
            ec.Beam.Lb=0;
            Expect(Assessment.For(ec).Blocked,"missing LT");
            ec.Beam.Method=5;
            Near(Assessment.For(ec).Mby,152.437,1e-8,"bracing");
            ec.Beam.Method=3;
            Expect(Assessment.For(ec).Blocked,"auto Lb missing");
            ec.Beam.Lb=4; ec.N=1200;
            a=Assessment.For(ec);
            Expect(a.Alert && !a.Blocked && !a.Checks.Any(r=>r.Name=="N + My + Mz · z"),"axial domain");
            a=Assessment.For(sia);
            Near(a.Mcr,471.3901,0.0001,"SIA Mcr");
            Near(U(a,"N + My + Mz · y"),0.5534,0.00006,"SIA 50 y");
            Near(U(a,"N + My + Mz · z"),0.5863,0.00006,"SIA 50 z");
            // Bernmobil, 205_L10_33_221130_TB_GL_Verbau, pp. 52-53. Section (43) only.
            sia.N=0; sia.Extra.My=77.5; sia.Extra.Mz=0; sia.Extra.Vz=183.2;
            a=Assessment.For(sia);
            Near(a.MvRd,99.1931,0.0001,"SIA 43");
            Near(U(a,"My + Vz"),0.781,0.0005,"Bernmobil HEB180");
            sia.N=4000;
            a=Assessment.For(sia);
            Expect(a.Alert && a.Notes.Contains("N ≥ Ncr") && !a.Checks.Any(r=>r.Name=="N + My + Mz · z"),"Euler singularity");
            sia.N=50; sia.Extra.Vz=0;
            sia.Profile="IPE 270"; sia.Fy=355;
            a=Assessment.For(sia);
            Expect(!a.Blocked && a.Tag=="Clasa 3","IPE 270 class 3");
            Near(a.MyRd,5789e4/135*355/1.05e6,0.00001,"class 3 Wel");
            sia.Profile="IPE 300";
            Expect(Assessment.For(sia).Blocked,"class 4");
            sia.Profile="PL"; sia.Extra.My=0;
            Expect(!Assessment.For(sia).Blocked,"flat axial");
            sia.Extra.My=1;
            Expect(Assessment.For(sia).Blocked,"flat bending");
            sia.Profile="WELD"; sia.Fy=235;
            Expect(!Assessment.For(sia).Blocked,"welded symmetric I");
            sia.Profile="ROR 88.9x4";
            Expect(!Assessment.For(sia).Blocked,"round tube SIA");
            sia.Standard="EC3-2005";
            Expect(Assessment.For(sia).Blocked,"EC3 ROR table B.1");
            sia.Profile="RRW 100x100x6.3";
            Expect(!Assessment.For(sia).Blocked,"square tube EC3");
            sia.Profile="RRW 120x80x6.3";
            Expect(Assessment.For(sia).Blocked,"rectangular tube auto");
            sia.Beam.Method=5;
            Expect(!Assessment.For(sia).Blocked,"rectangular tube braced");
            foreach(string norm in new[]{"SIA","EC3"})
            {
                var high=Assessment.For(Project.Read("examples/My-Vz-"+norm+".metal"));
                Expect(!high.Blocked && !high.Alert && high.MvRd<high.MyRd && high.ShearReduction>0,"My+Vz example "+norm);
            }
            double psi;
            Expect(Project.ParsePsi("-0.75",out psi) && psi==-0.75,"signed psi");
            foreach(string wrong in new[]{"-1.000001","-0,5","1.01","+0.1","--0.7","- 0.4","0,5","NaN"})
                Expect(!Project.ParsePsi(wrong,out psi),"psi "+wrong);
            foreach(var code in new[]{"EC3-2005","SIA263-2013"})
            foreach(var s in Section.Catalog.Values)
            foreach(int fy in Engine.Steels)
            {
                var p=new Project{Profile=s.Name,Standard=code,N=10,Fy=fy,Ly=3,Lz=3,
                    Extra=new Extra{Mode=4,My=1,Mz=0.5,Vz=5}, Beam=new BeamSettings{Method=s.IShape?3:5,Lb=3,Vy=2}};
                a=Assessment.For(p);
                Expect(a.Blocked?a.Checks.Count==0:a.Checks.Count>5 && a.Checks.All(u=>u.Ratio>=0 && u.Ratio<=double.MaxValue),"valid ratios "+p.Profile);
                if(s.IShape && Engine.Compression(s,fy,3,3,p.Sia).SectionClass<4) Expect(!a.Blocked && a.Mcr>0,"I/H "+p.Profile);
                if(s.OpenAsymmetric) Expect(a.Blocked,"open "+p.Profile);
            }
            Console.WriteLine("Combined: "+count+" checks passed.");
        }
    }
}
