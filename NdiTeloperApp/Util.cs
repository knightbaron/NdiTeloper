using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace NdiTeloperApp
{
    public static class Util
    {

        public static string LogDate()
        {
            DateTime now = DateTime.Now;
            return String.Format("{0}/{1}/{2} {3}:{4}:{5}.{6}"
                , now.Year.ToString("0000")
                , now.Month.ToString("00")
                , now.Day.ToString("00")
                , now.Hour.ToString("00")
                , now.Minute.ToString("00")
                , now.Second.ToString("00")
                , now.Millisecond.ToString("000"));
        }
    }


}
