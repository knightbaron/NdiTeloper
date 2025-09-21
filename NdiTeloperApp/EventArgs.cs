using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace NdiTeloperApp
{
    public class KoumokuTouchEvArg
    {
        public int KoumokuIndex {  get; set; } = 0;

        public int ResourceIndex { get; set; } = 0;

        public KoumokuTouchEvArg() { }

        public KoumokuTouchEvArg(int no, int index) 
        {
            KoumokuIndex = no;
            ResourceIndex = index;
        }
    }

    public class ThumnailTouchEvArg
    {
        public int Index { get; set; } = 0;

        public ThumnailTouchEvArg() { }

        public ThumnailTouchEvArg(int index)
        {
            Index = index;
        }
    }
}
