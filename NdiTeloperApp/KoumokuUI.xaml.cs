using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace NdiTeloperApp
{
    /// <summary>
    /// KoumokuUI.xaml の相互作用ロジック
    /// </summary>
    public partial class KoumokuUI : UserControl
    {
        private int No = 0;

        private Brush ODD_COLOR = new SolidColorBrush(Color.FromArgb(32, 0, 0, 255));
        private Brush EVEN_COLOR = new SolidColorBrush(Color.FromArgb(32, 255, 255, 0));

        public event EventHandler<KoumokuTouchEvArg> TouchEv;

        private List<Thumnail> RESOURCE_UI = new List<Thumnail>();

        public KoumokuUI()
        {
            InitializeComponent();
        }

        public void Init(KoumokuInfo info , int Odd)
        {
            No = info.No;
            this.No_Label.Content = info.No.ToString("00");
            this.Title.Content = info.Title;

            int count = info.Thumnail.Count;

            for (int i = 0; i < count; i++)
            {
                Thumnail telopUI = new Thumnail();
                telopUI.Init(info.Thumnail[i] , i);
                //Viewer.Items.Add(telopUI);

                KoumokuView.Children.Add(telopUI);

                telopUI.TouchEv += TelopUI_TouchEv;
                RESOURCE_UI.Add(telopUI);
            }

            if (Odd == 0)
            {
                BodyFrame.Fill = ODD_COLOR;
            }
            else
            {
                BodyFrame.Fill = EVEN_COLOR;
            }

            this.Width = 1700;
            this.Height = 260;
        }

        public void Reset()
        {
            for(int i = 0; i < RESOURCE_UI.Count ; i++)
            {
                //イベント解放
                RESOURCE_UI[i].TouchEv -= TelopUI_TouchEv;
            }

            //クリア
            RESOURCE_UI.Clear();
        }

        private void TelopUI_TouchEv(object sender, ThumnailTouchEvArg e)
        {
            KoumokuTouchEvArg args = new KoumokuTouchEvArg(No, e.Index);
            TouchEv?.Invoke(this, args);
        }


        public bool SearchNewNext(int Index , out int NewNextIndex)
        {
            NewNextIndex = 0;
            Debug.Print("SearchNewNext (Idx : {0} , ResourceNum : {1})", Index, RESOURCE_UI.Count);
            for(int i = Index ; i < RESOURCE_UI.Count ; i++)
            {
                //対象が有効なリソースの場合
                if (RESOURCE_UI[i].IsEnableThumnail)
                {
                    NewNextIndex = i;
                    return true;
                }
            }
            return false;
        }


        public void RemoveNext(int Index)
        {
            try
            {
                RESOURCE_UI[Index].RemoveNext();
            }
            catch(Exception e)
            {

            }
        }

        public void SetNext(int Index)
        {
            try
            {
                RESOURCE_UI[Index].SetNext();
            }
            catch (Exception e)
            {

            }
        }

        public void RemoveOA(int Index)
        {
            try
            {
                RESOURCE_UI[Index].RemoveOA();
            }
            catch (Exception e)
            {

            }
        }

        public void SetOA(int Index)
        {
            try
            {
                RESOURCE_UI[Index].SetOA();
            }
            catch (Exception e)
            {

            }
        }

        public void SetBoth(int Index)
        {
            try
            {
                RESOURCE_UI[Index].SetBoth();
            }
            catch (Exception e)
            {

            }
        }
    }
}
