using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using System;

namespace ErettsegiApp
{
    public class Tetel
    {
        public int Id { get; set; }
        public string? Tantargy { get; set; }
        public int Sorszam { get; set; }
        public string? Cim { get; set; }
        public string? Leiras { get; set; }
        public bool Megtanulva { get; set; }
        public string? MegtanulvaDatuma { get; set; }
        public string? Nehezseg { get; set; }
        public int IrasbeliPont { get; set; }
    }

    public class Jutalom
    {
        public string? Nev { get; set; }
        public int CelErtek { get; set; }
    }
}
