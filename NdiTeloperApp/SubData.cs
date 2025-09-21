using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Drawing;

namespace NdiTeloperApp
{
    public class BoolLock<T>
    {
        public bool Value { get; set; } = false;

        private object Lock = new object();

        public BoolLock() { }

        public void Set(bool value)
        {
            lock (Lock)
            {
                Value = value;
            }
        }

        public bool Get()
        {
            bool value;
            lock (Lock)
            {
                value = Value;
            }
            return value;
        }
    }


    public class TelopSendInfo
    {
        public List<Bitmap> Data { get; set; } = new List<Bitmap>();

        public Bitmap LatestBmp { get; set; } = null;

        public TelopSendInfo() { }

        public TelopSendInfo(List<Bitmap> data, Bitmap latestBmp)
        {
            Data = data;
            LatestBmp = latestBmp;
        }
    }


    public class ThumnailInfo
    {
        public string Title { get; set; } = String.Empty;

        public string Path {  get; set; } = String.Empty;

        public ThumnailInfo() { }

        public ThumnailInfo(string title, string path)
        {
            Title = title;
            Path = path;
        }
    }

    public class KoumokuInfo
    {
        public string Title { get; set; } = String.Empty;

        public int No { get; set; } = 0;

        public List<ThumnailInfo> Thumnail {  get; set; } = new List<ThumnailInfo>();

        public KoumokuInfo() { }

        public KoumokuInfo(string title, int index, List<ThumnailInfo> list)
        {
            Title= title;
            No = index;
            Thumnail = list;
        }
    }

    public class SelectInfo
    {
        public int Koumoku { get; set; } = 0;

        public int Resource {  get; set; } = 0;

        private object Lock { get; set; } = new object();

        public SelectInfo() { }

        public void Set(int koumoku, int resource)
        {
            lock (Lock)
            {
                Koumoku = koumoku;
                Resource = resource;
            }
        }

        public void Get(out int koumoku, out int resource)
        {
            lock (Lock)
            {
                koumoku = Koumoku;
                resource = Resource;
            }
        }
    }

}
