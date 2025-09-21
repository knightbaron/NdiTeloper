using NewTek.NDI;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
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
    /// TelopUI.xaml の相互作用ロジック
    /// </summary>
    public partial class Thumnail : UserControl
    {
        private int Index = 0;

        /// <summary>
        /// 有効なリソース
        /// </summary>
        public bool IsEnableThumnail = true;
        public event EventHandler<ThumnailTouchEvArg> TouchEv;

        private Brush DEFAULT_COLOR = new SolidColorBrush(Color.FromArgb(0, 0, 0, 0));
        private Brush OA_COLOR = new SolidColorBrush(Color.FromArgb(255, 255, 0, 0));
        private Brush NEXT_COLOR = new SolidColorBrush(Color.FromArgb(255, 0, 255, 0));

        public Thumnail()
        {
            InitializeComponent();
        }

        public void Init(ThumnailInfo info, int index)
        {
            try
            {
                Index = index;
                
                if (File.Exists(info.Path))
                {
                    BitmapImage source = new BitmapImage();
                    source.BeginInit();
                    source.UriSource = new Uri(info.Path);
                    source.EndInit();
                    this.Sumnail.Source = source;

                    IsEnableThumnail = true;
                }
                else
                {
                    if (MainWindow.ResourceNoneSampleImage != null)
                    {
                        this.Sumnail.Source = MainWindow.ResourceNoneSampleImage;
                    }
                    IsEnableThumnail = false;
                }

                this.Title.Content = info.Title;
                this.OANEXT.BorderBrush = DEFAULT_COLOR;

                this.Width = 264;
                this.Height = 186;
            }
            catch(Exception  e)
            {
                Debug.Print("TelopUI Set Exception\n{0}", e.ToString());
            }
        }

        private void MouseLeftButtonUp_Event(object sender, MouseButtonEventArgs e)
        {
            //Debug.Print("{0} => Index : {1}", Util.LogDate(), Index);
            if (!IsEnableThumnail) return;

            ThumnailTouchEvArg args = new ThumnailTouchEvArg(Index);
            TouchEv?.Invoke(this, args);
        }

        /// <summary>
        /// NEXTを外す
        /// </summary>
        public void RemoveNext()
        {
            Dispatcher.BeginInvoke(new Action(() =>
            {
                OANEXT.Visibility = Visibility.Visible;
                OANEXT.BorderBrush = DEFAULT_COLOR;

                OA_BORDER.Visibility = Visibility.Hidden;
                NEXT_BORDER.Visibility = Visibility.Hidden;
            }));
        }

        /// <summary>
        /// NEXTをつける
        /// </summary>
        public void SetNext()
        {
            Dispatcher.BeginInvoke(new Action(() =>
            {
                OANEXT.Visibility = Visibility.Visible;
                OANEXT.BorderBrush = NEXT_COLOR;

                OA_BORDER.Visibility = Visibility.Hidden;
                NEXT_BORDER.Visibility = Visibility.Hidden;
            }));
        }

        /// <summary>
        /// OAを外す
        /// </summary>
        public void RemoveOA()
        {
            Dispatcher.BeginInvoke(new Action(() =>
            {
                OANEXT.Visibility = Visibility.Visible;
                OANEXT.BorderBrush = DEFAULT_COLOR;

                OA_BORDER.Visibility = Visibility.Hidden;
                NEXT_BORDER.Visibility = Visibility.Hidden;
            }));
        }

        /// <summary>
        /// OAをつける
        /// </summary>
        public void SetOA()
        {
            Dispatcher.BeginInvoke(new Action(() =>
            {
                OANEXT.Visibility = Visibility.Visible;
                OANEXT.BorderBrush = OA_COLOR;

                OA_BORDER.Visibility = Visibility.Hidden;
                NEXT_BORDER.Visibility = Visibility.Hidden;
            }));
        }

        public void SetBoth()
        {
            Dispatcher.BeginInvoke(new Action(() =>
            {
                OANEXT.Visibility = Visibility.Hidden;

                OA_BORDER.Visibility = Visibility.Visible;
                NEXT_BORDER.Visibility = Visibility.Visible;
            }));
        }
    }
}
