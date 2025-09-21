using NewTek.NDI;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Windows.Media;
using Drawing = System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Drawing;
using System.Windows.Media.Imaging;
using Microsoft.WindowsAPICodePack.Dialogs;
using NdiTeloperApp.Properties;
using System.Text.RegularExpressions;

namespace NdiTeloperApp
{
    /// <summary>
    /// MainWindow.xaml の相互作用ロジック
    /// </summary>
    public partial class MainWindow : Window
    {
        /// <summary>初期化状態</summary>
        private bool IsAppInitialized = false;

        /// <summary>設定</summary>
        private static Setting mSetting = null;

        /// <summary>終了用Queue</summary>
        private ConcurrentQueue<bool> EndAppQueue = new ConcurrentQueue<bool>();

        #region NDI送信
        /// <summary>PGM送信スレッド</summary>
        private Thread PgmThread = null;
        /// <summary>PST送信スレッド</summary>
        private Thread PstThread = null;

        private BoolLock<bool> IsPgmNeed = new BoolLock<bool>();
        private BoolLock<bool> IsPstNeed = new BoolLock<bool>();


        private ConcurrentQueue<TelopSendInfo> PstQueue = new ConcurrentQueue<TelopSendInfo>();
        private ConcurrentQueue<TelopSendInfo> PgmQueue = new ConcurrentQueue<TelopSendInfo>();
        private ConcurrentQueue<bool> PgmOffQueue = new ConcurrentQueue<bool>();
        private ConcurrentQueue<bool> PstOffQueue = new ConcurrentQueue<bool>();

        #endregion

        #region 番組管理

        /// <summary>番組全リソース</summary>
        private List<List<TelopSendInfo>> RAWDATA = new List<List<TelopSendInfo>>();

        /// <summary>項目パネル</summary>
        private List<KoumokuUI> KOUMOKU_UI = new List<KoumokuUI>();

        private SelectInfo OA_SELECT = new SelectInfo();
        private SelectInfo NEXT_SELECT = new SelectInfo();

        #endregion

        #region ログ
        private static LogLib mLog = null;
        /// <summary>ログ保存先（デフォルト)</summary>
        public const string LogDefaultDir = "Log/";
        #endregion

        private string AppSettingPath = "AppSetting.xml";

        private string DeveloperDir = "Developer/";
        private string TelopNoneImageFileName = "NoneImage.png";

        ///<summary>表示なし用画像</summary>
        public static BitmapImage ResourceNoneSampleImage = null;

        public MainWindow()
        {
            InitializeComponent();
        }

        #region 初期化
        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            IsAppInitialized = Init();
            if (!IsAppInitialized)
            {
                this.Close();
                return;
            }
        }

        /// <summary>
        /// アプリ初期化
        /// </summary>
        /// <returns></returns>
        private bool Init()
        {
            try
            {
                mSetting = new Setting();
                mSetting.LogEnable = true;
                mSetting.LogDir = LogDefaultDir;

                if (!File.Exists(AppSettingPath))
                {
                    MessageBox.Show("アプリ設定ファイルが存在しません。", "初期化エラー", MessageBoxButton.OK, MessageBoxImage.Error);
                    return false;
                }

                mSetting = (Setting)XmlFileTool.XmlFileRead(AppSettingPath, mSetting);
                if (mSetting == null)
                {
                    MessageBox.Show("アプリ設定ファイルの読み込みに失敗しました。", "初期化エラー", MessageBoxButton.OK, MessageBoxImage.Error);
                    return false;
                }

                if (mSetting.LogEnable)
                {
                    string LogDir = LogDefaultDir;
                    if (Directory.Exists(mSetting.LogDir))
                    {
                        LogDir = mSetting.LogDir;
                    }
                    if (!Directory.Exists(LogDir))
                    {
                        Directory.CreateDirectory(LogDir);
                    }
                    mSetting.LogDir = LogDir;

                    mLog = new LogLib();
                    if (!mLog.Init(LogDir, "AppLog"))
                    {
                        MessageBox.Show("ログの初期化に失敗しました。", "初期化エラー", MessageBoxButton.OK, MessageBoxImage.Error);
                        return false;
                    }
                }

                if (mSetting.SendPgmName == String.Empty)
                {
                    LogWrite("Invalid SendPgmName ({0})", mSetting.SendPgmName);
                    MessageBox.Show("PGMの名称が不正です。", "初期化エラー", MessageBoxButton.OK, MessageBoxImage.Error);
                    return false;
                }

                if (mSetting.SendPstName == String.Empty)
                {
                    LogWrite("Invalid SendPstName ({0})", mSetting.SendPstName);
                    MessageBox.Show("PSTの名称が不正です。", "初期化エラー", MessageBoxButton.OK, MessageBoxImage.Error);
                    return false;
                }

                if (mSetting.SendPgmName == mSetting.SendPstName)
                {
                    LogWrite("Same Name Set PGM and PST (PGM : {0} , PST : {1})", mSetting.SendPgmName, mSetting.SendPstName);
                    MessageBox.Show("PGMとPSTの名称が一致しています。", "初期化エラー", MessageBoxButton.OK, MessageBoxImage.Error);
                    return false;
                }

                string NonePath = Environment.CurrentDirectory + "/" + DeveloperDir + TelopNoneImageFileName;
                if (File.Exists(NonePath))
                {
                    BitmapImage source = new BitmapImage();
                    source.BeginInit();
                    source.UriSource = new Uri(NonePath);
                    source.EndInit();
                    ResourceNoneSampleImage = source;
                }
                else
                {
                    Debug.Print("TelopNoneImageFileName Not Exist");
                }

                //表示用NDI
                string computerName = System.Net.Dns.GetHostName();

                try
                {
                    String PgmUriString = String.Format("ndi://{0}/{1}", computerName, mSetting.SendPgmName);
                    Uri PgmSourceUri;
                    if (Uri.TryCreate(PgmUriString, UriKind.Absolute, out PgmSourceUri))
                    {
                        PgmMediaElement.Source = PgmSourceUri;
                    }
                    PgmMediaExist_Label.Visibility = Visibility.Hidden;
                }
                catch(Exception ex)
                {
                    LogWrite("PgmMediaSet Exception\n{0}", ex.ToString());
                }

                try
                {
                    String PstUriString = String.Format("ndi://{0}/{1}", computerName, mSetting.SendPstName);
                    Uri PstSourceUri;
                    if (Uri.TryCreate(PstUriString, UriKind.Absolute, out PstSourceUri))
                    {
                        PstMediaElement.Source = PstSourceUri;
                    }
                    PstMediaExist_Label.Visibility = Visibility.Hidden;
                }
                catch (Exception ex)
                {
                    LogWrite("PstMediaSet Exception\n{0}",ex.ToString());
                }

                PgmThread = new Thread(new ThreadStart(PgmThreadProc));
                PgmThread.Start();

                PstThread = new Thread(new ThreadStart(PstThreadProc));
                PstThread.Start();

                //番組選択
                SelectPgm();

                LogWrite("Initialize Success");
                return true;
            }
            catch (Exception e)
            {
                LogWrite("Init Exception\n{0}", e.ToString());
                MessageBox.Show("初期化にて例外が発生しました。");
                return false;
            }
        }

        #endregion

        #region 終了

        private void Window_KeyDown(object sender, KeyEventArgs e)
        {
            if (!e.IsRepeat
                & Keyboard.GetKeyStates(Key.LeftCtrl).HasFlag(KeyStates.Down)
                & Keyboard.GetKeyStates(Key.X).HasFlag(KeyStates.Down))
            {
                MessageBoxResult res = MessageBox.Show("アプリケーションを終了しますか？", "終了確認", MessageBoxButton.YesNo, MessageBoxImage.Question);
                if (res == MessageBoxResult.Yes)
                {
                    LogWrite("AppEnd By User");
                    this.Close();
                    return;
                }
            }
        }

        private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            if (IsAppInitialized)
            {
                MessageBoxResult res = MessageBox.Show("アプリケーションを終了しますか？", "終了確認", MessageBoxButton.YesNo, MessageBoxImage.Question);
                if (res != MessageBoxResult.Yes)
                {
                    e.Cancel = true;
                    return;
                }
            }
        }

        private void Window_Closed(object sender, System.EventArgs e)
        {
            End();
        }

        private void End()
        {
            try
            {
                LogWrite("End Accpet");
                EndAppQueue.Enqueue(true);
                Task.Delay(200).Wait();

                try
                {
                    if (PgmThread != null)
                    {
                        PgmThread.Abort();
                    }
                }
                catch { }

                try
                {
                    if (mLog != null)
                    {
                        mLog.End();
                    }
                }
                catch { }
            }
            catch (Exception e)
            {
                LogWrite("End Exception\n{0}", e.ToString());
            }
        }

        #endregion


        #region 番組読み込み

        private void SelectPgm()
        {
            try
            {
                LogWrite("SelectPgm Accept");
                #region ファイル読み込み
                string path = "";
                using (var cofd = new CommonOpenFileDialog()
                {
                    Title = "番組ファイルを選択してください",
                    InitialDirectory = Environment.CurrentDirectory,
                    IsFolderPicker = false,
                })
                {
                    if (cofd.ShowDialog() != CommonFileDialogResult.Ok)
                    {
                        LogWrite("Pgm Not Selected");
                        return;
                    }

                    path = cofd.FileName;
                }

                if (!File.Exists(path))
                {
                    LogWrite("Select Pgm Not Exist");
                    MessageBox.Show("ファイルが存在しません。");
                    return;
                }
                BangumiSetting setting = new BangumiSetting();
                setting = (BangumiSetting)XmlFileTool.XmlFileRead(path, setting);
                if (setting == null)
                {
                    LogWrite("Fail to Load PgmFile");
                    MessageBox.Show("番組ファイルの読み込みに失敗しました。", "番組選択エラー", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }
                #endregion

                StackViewer.Children.Clear();

                for(int i = 0;i < KOUMOKU_UI.Count;i++)
                {
                    KOUMOKU_UI[i].Reset();
                    KOUMOKU_UI[i].TouchEv -= NextTouchEvent;
                }
                KOUMOKU_UI.Clear();

                #region 情報処理
                List<List<TelopSendInfo>> PgmSendInfo = new List<List<TelopSendInfo>>();

                if (setting.Koumoku.Count == 0)
                {
                    LogWrite("Select Pgm is None Koumoku");
                    MessageBox.Show("項目が存在しません。", "番組選択エラー", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                if (setting.Title == null)
                {
                    //適当に設定しておく
                    setting.Title = "----";
                }

                //項目に対してチェック
                for (int i = 0; i < setting.Koumoku.Count; i++)
                {
                    List<ThumnailInfo> KoumokuThumnail = new List<ThumnailInfo>();
                    List<TelopSendInfo> KoumokuSendInfo = new List<TelopSendInfo>();

                    if (setting.Koumoku[i].Title == null)
                    {
                        //適当に設定しておく
                        setting.Koumoku[i].Title = "----";
                    }


                    if (setting.Koumoku[i].Resoruces.Count > 0)
                    {

                        for (int k = 0; k < setting.Koumoku[i].Resoruces.Count;k++)
                        {
                            if (setting.Koumoku[i].Resoruces[k].Title == null)
                            {
                                //適当に設定しておく
                                setting.Koumoku[i].Resoruces[k].Title = "----";
                            }

                            if (setting.Koumoku[i].Resoruces[k].FolderPath == null)
                            {
                                MessageBox.Show("テロップの指定が不正です。", "番組選択エラー", MessageBoxButton.OK, MessageBoxImage.Error);
                                return;
                            }

                            if ((setting.Koumoku[i].Resoruces[k].Title == String.Empty) 
                                || (setting.Koumoku[i].Resoruces[k].FolderPath == String.Empty))
                            {
                                //未設定つまりはその項目では使用しない

                                //困るので追加
                                ThumnailInfo thumnailInfo = new ThumnailInfo("なし", string.Empty);
                                KoumokuThumnail.Add(thumnailInfo);

                                TelopSendInfo telopSendInfo = new TelopSendInfo(new List<Bitmap>(), null);
                                KoumokuSendInfo.Add(telopSendInfo);
                            }
                            else
                            {
                                if (!Directory.Exists(setting.Koumoku[i].Resoruces[k].FolderPath))
                                {
                                    MessageBox.Show("指定されたパスにテロップが存在しません。", "番組選択エラー", MessageBoxButton.OK, MessageBoxImage.Error);
                                    return;
                                }

                                if (!LoadResource(setting.Koumoku[i].Resoruces[k].FolderPath, out List<Bitmap> Resource, out string LastFilePath))
                                {
                                    MessageBox.Show("テロップ情報の読み込みに失敗しました。", "番組選択エラー", MessageBoxButton.OK, MessageBoxImage.Error);
                                    return;
                                }

                                //表示用
                                ThumnailInfo thumnailInfo = new ThumnailInfo(setting.Koumoku[i].Resoruces[k].Title, LastFilePath);
                                KoumokuThumnail.Add(thumnailInfo);

                                //送信用
                                TelopSendInfo telopSendInfo = new TelopSendInfo(Resource, Resource[Resource.Count - 1]);
                                KoumokuSendInfo.Add(telopSendInfo);
                            }

                            //1項目あたりの最大表示数を6固定としているため、本件では設定ファイルに7件目以降は捨てる
                            if (KoumokuThumnail.Count == 6)
                            {
                                break;
                            }
                        }
                    }
                    //項目にテロップなし
                    else
                    {
                        //困るので追加
                        ThumnailInfo thumnailInfo = new ThumnailInfo("なし",string.Empty);
                        KoumokuThumnail.Add(thumnailInfo);

                        TelopSendInfo telopSendInfo = new TelopSendInfo(new List<Bitmap>() , null);
                        KoumokuSendInfo.Add(telopSendInfo);
                    }


                    //項目として、表示実施
                    KoumokuInfo KoumokuInfo = new KoumokuInfo(setting.Koumoku[i].Title, i, KoumokuThumnail);
                    KoumokuUI koumokuUI = new KoumokuUI();
                    koumokuUI.Init(KoumokuInfo, (i+2) % 2);
                    koumokuUI.TouchEv += NextTouchEvent;

                    StackViewer.Children.Add(koumokuUI);
                    KOUMOKU_UI.Add(koumokuUI);

                    PgmSendInfo.Add(KoumokuSendInfo);
                }

                //全リソース情報を更新
                RAWDATA = new List<List<TelopSendInfo>>(PgmSendInfo);

                #endregion

                #region 情報更新

                //新OAの次の有効項目をNEXTにする
                int NewNextKoumoku = 0;
                int NewNextResource = 0;
                bool IsExist = false;

                //新OA項目、または新OA項目以降の項目がNEXT対象
                for (int koumoku = 0; koumoku < KOUMOKU_UI.Count; koumoku++)
                {
                    //新OA項目と同じ項目の場合は検索開始位置は新OAリソースの次のものとなる
                    if (KOUMOKU_UI[koumoku].SearchNewNext(0, out int NewNextIndex))
                    {
                        NewNextKoumoku = koumoku;
                        NewNextResource = NewNextIndex;
                        IsExist = true;
                        break;
                    }
                }

                if (IsExist)
                {
                    //PST送信につっこむ
                    PstQueue.Enqueue(RAWDATA[NewNextKoumoku][NewNextResource]);

                    //NEXTをNEXT表示
                    //KOUMOKU_UI[NewNextKoumoku].SetNext(NewNextResource);

                    //OAは表示対象なし

                    //OAとNEXTは必ず一致するので、両方表示
                    KOUMOKU_UI[NewNextKoumoku].SetBoth(NewNextResource);

                    //NEXT情報更新
                    NEXT_SELECT.Set(NewNextKoumoku, NewNextResource);
                    LogWrite("NEXT -> Koumoku={0} , Resource={1}", NewNextKoumoku, NewNextResource);

                    //OA情報更新(NEXTと同じとなる）
                    OA_SELECT.Set(NewNextKoumoku, NewNextResource);
                    LogWrite("OA -> Koumoku={0} , Resource={1}", NewNextKoumoku, NewNextResource);

                    Take_Button.IsEnabled = true;
                }
                else
                {
                    //有効なPGMが存在しないというのは本来NGだが、いったんこのままとする
                    LogWrite("NEXT -> NONE");
                    Take_Button.IsEnabled = false;
                    PstOffQueue.Enqueue(true);
                }

                //どちらにせよOAは存在しない
                PgmOffQueue.Enqueue(true);

                #endregion

                this.Bangumi_Label.Content = setting.Title;

                LogWrite("SelectPgm Success");
            }
            catch (Exception e)
            {
                LogWrite("SelectPgm Exception\n{0}",e.ToString());
            }
        }

        private void SelectPgm_Click(object sender, RoutedEventArgs e)
        {
            SelectPgm();
        }

        private bool LoadResource(string dir, out List<Bitmap> List, out string LastFilePath)
        {
            List = new List<Bitmap>();
            LastFilePath = String.Empty;
            try
            {
                if (!Directory.Exists(dir))
                {
                    LogWrite("Resource Directory Not Exist ({0})", dir);
                    return false;
                }
                string[] files = Directory.GetFiles(dir);


                if (files.Length <= 0)
                {
                    LogWrite("Resource Not Exist");
                }

                //番号順に昇順並べ替え
                Array.Sort(files);

                foreach (string path in files)
                {
                    string file = System.IO.Path.GetFileName(path);
                    string name = System.IO.Path.GetFileNameWithoutExtension(path);
                    Bitmap bmp = new Bitmap(path);
                    //Debug.Print("Width : {0} , Height : {1}", bmp.Width, bmp.Height);
                    List.Add(bmp);
                }

                if (List.Count <= 0)
                {
                    LogWrite("Bmp Source None");
                    return false;
                }

                LastFilePath = files[files.Length - 1];
                LogWrite("LoadResource Success (Num : {0})", List.Count);
                return true;
            }
            catch (Exception e)
            {
                LogWrite("LoadResource Exception\n{0}", e.ToString());
                return false;
            }
        }

        #endregion

        #region PGM送信

        private void PgmThreadProc()
        {
            try
            {
                LogWrite("PgmThreadProc Activate");

                TelopSendInfo OaData = new TelopSendInfo();

                List<Bitmap> SendData = new List<Bitmap>();
                int SendIndex = 0;
                Drawing.Bitmap Telop = new Bitmap(1920, 1080);
                Drawing.Bitmap LatestBmp = new Bitmap(1920, 1080);

                String failoverName = String.Format("{0} ({1})", System.Net.Dns.GetHostName(), mSetting.SendPgmName);

                IsPgmNeed.Set(false);

                // this will show up as a source named "Example" with all other settings at their defaults
                using (Sender sendInstance = new Sender(mSetting.SendPgmName, true, false, null, failoverName))
                {
                    int fps = 0;
                    fps = 30030;

                    using (VideoFrame videoFrame = new VideoFrame(1920, 1080, (16.0f / 9.0f), fps, 1001))
                    using (AudioFrame audioFrame = new AudioFrame(1700, 48000, 2))
                    {
                        using (Drawing.Bitmap bmp = new Drawing.Bitmap(videoFrame.Width, videoFrame.Height, videoFrame.Stride, System.Drawing.Imaging.PixelFormat.Format32bppPArgb, videoFrame.BufferPtr))
                        using (Drawing.Graphics graphics = Drawing.Graphics.FromImage(bmp))
                        {
                            while (EndAppQueue.IsEmpty)
                            {
                                try
                                {
                                    // are we connected to anyone?
                                    if (sendInstance.GetConnections(10000) < 1)
                                    {
                                        if (IsPgmNeed.Get())
                                        {
                                            LogWrite("Anyone Need Not PGM Resource");
                                            UpdatePgmStatus(false);
                                        }
                                        Task.Delay(100).Wait();
                                        continue;
                                    }

                                    //受信あり
                                    if (!IsPgmNeed.Get())
                                    {
                                        LogWrite("Someone Need PGM Resource");
                                        UpdatePgmStatus(true);
                                    }

                                    //無音音声送信
                                    FillAudioBuffer(audioFrame, false);
                                    sendInstance.Send(audioFrame);


                                    //映像初期化（透明）
                                    graphics.Clear(Drawing.Color.Transparent);

                                    //OAの要求がある場合、最優先
                                    if (!PgmQueue.IsEmpty)
                                    {
                                        //送信データをすべてクリアする
                                        OaData = new TelopSendInfo();
                                        SendIndex = 0;

                                        GC.Collect();

                                        //PGMの情報取得
                                        if (!PgmQueue.TryDequeue(out OaData))
                                        {
                                            LogWrite("Fail to Get OAData");
                                            continue;
                                        }

                                        LogWrite("Pgm Data Update");

                                        //テロップ情報更新
                                        SendData = new List<Bitmap>(OaData.Data);
                                        LatestBmp = OaData.LatestBmp;
                                    }

                                    
                                    if (PgmOffQueue.IsEmpty)
                                    {
                                        //OAを出し続けていい

                                        //送信すべきデータあり
                                        if (SendData.Count > 0)
                                        {
                                            //リスト内に送信データあり
                                            if (SendIndex < SendData.Count)
                                            {
                                                Telop = SendData[SendIndex];
                                                SendIndex++;
                                            }

                                            //最終フレーム+1
                                            else if (SendIndex == SendData.Count)
                                            {
                                                //OFF
                                                LogWrite("Pgm Data Reach End");
                                                SendIndex++;
                                            }

                                            //リスト内のすべてのリソースを送信済み
                                            else
                                            {
                                                Telop = LatestBmp;
                                            }

                                            graphics.DrawImage(Telop, 0, 0, 1920, 1080);
                                        }
                                    }
                                    //PGMのOFF要求
                                    else
                                    {
                                        //OFF要求
                                        PgmOffQueue.TryDequeue(out _);

                                        //送信データをすべてクリアする
                                        OaData = new TelopSendInfo();
                                        SendIndex = 0;
                                        SendData.Clear();

                                        GC.Collect();

                                        //初期化フレームを送るため、処理なし
                                        LogWrite("Pgm Data Clear");
                                    }

                                    //送信
                                    sendInstance.Send(videoFrame);
                                }
                                catch (Exception e)
                                {
                                    if (EndAppQueue.IsEmpty)
                                    {
                                        LogWrite("PgmThreadProc Send Exception\n{0}", e.ToString());
                                    }
                                }

                            }
                        }
                    }
                }
            }
            catch (Exception e)
            {
                if (EndAppQueue.IsEmpty)
                {
                    LogWrite("PgmThreadProc Exception\n{0}", e.ToString());
                }
            }

            LogWrite("PgmThreadProc DeActivate");
        }

        private void UpdatePgmStatus(bool st)
        {
            try
            {
                IsPgmNeed.Set(true);

                Dispatcher.BeginInvoke(new Action(() =>
                { 
                    if (st)
                    {
                                            
                    }
                    else
                    {

                    }
                }));

            
            }
            catch { }
        }

        #endregion

        #region PST送信

        private void PstThreadProc()
        {
            try
            {
                LogWrite("PstThreadProc Activate");

                TelopSendInfo NextData = new TelopSendInfo();

                List<Bitmap> SendData = new List<Bitmap>();
                int SendIndex = 0;
                Drawing.Bitmap Telop = new Bitmap(1920, 1080);
                Drawing.Bitmap LatestBmp = new Bitmap(1920,1080);

                IsPstNeed.Set(false);

                String failoverName = String.Format("{0} ({1})", System.Net.Dns.GetHostName(), mSetting.SendPstName);

                // this will show up as a source named "Example" with all other settings at their defaults
                using (Sender sendInstance = new Sender(mSetting.SendPstName, true, false, null, failoverName))
                {
                    int fps = 0;
                    fps = 30030;

                    using (VideoFrame videoFrame = new VideoFrame(1920, 1080, (16.0f / 9.0f), fps, 1001))
                    using (AudioFrame audioFrame = new AudioFrame(1700, 48000, 2))
                    {
                        using (Drawing.Bitmap bmp = new Drawing.Bitmap(videoFrame.Width, videoFrame.Height, videoFrame.Stride, System.Drawing.Imaging.PixelFormat.Format32bppPArgb, videoFrame.BufferPtr))
                        using (Drawing.Graphics graphics = Drawing.Graphics.FromImage(bmp))
                        {
                            while (EndAppQueue.IsEmpty)
                            {
                                try
                                {
                                    // are we connected to anyone?
                                    if (sendInstance.GetConnections(10000) < 1)
                                    {
                                        if (IsPstNeed.Get())
                                        {
                                            LogWrite("Anyone Need Not PST Resource");
                                            UpdatePstStatus(false);
                                        }
                                        Task.Delay(100).Wait();
                                        continue;
                                    }

                                    //受信あり
                                    if (!IsPstNeed.Get())
                                    {
                                        LogWrite("Someone Need PST Resource");
                                        UpdatePstStatus(true);
                                    }

                                    //無音音声送信
                                    FillAudioBuffer(audioFrame, false);
                                    sendInstance.Send(audioFrame);


                                    //映像初期化（透明）
                                    graphics.Clear(Drawing.Color.Transparent);

                                    //NEXTSETの要求がある場合、最優先
                                    if (!PstQueue.IsEmpty)
                                    {
                                        //送信データをすべてクリアする
                                        NextData = new TelopSendInfo();
                                        SendIndex = 0;

                                        GC.Collect();

                                        //NEXTSETの情報取得
                                        if (!PstQueue.TryDequeue(out NextData))
                                        {
                                            LogWrite("Fail to Get NextData");
                                            continue;
                                        }

                                        LogWrite("Pst Data Update");

                                        //テロップ情報更新
                                        SendData = new List<Bitmap>(NextData.Data);
                                        LatestBmp = NextData.LatestBmp;
                                    }

                                    if (PstOffQueue.IsEmpty)
                                    {
                                        //送信すべきデータあり
                                        if (SendData.Count > 0)
                                        {
                                            //リスト内に送信データあり
                                            if (SendIndex < SendData.Count)
                                            {
                                                Telop = SendData[SendIndex];
                                                SendIndex++;
                                            }

                                            //最終フレーム+1
                                            else if (SendIndex == SendData.Count)
                                            {
                                                //OFF
                                                LogWrite("Pst Data Reach End");
                                                SendIndex++;
                                            }

                                            //リスト内のすべてのリソースを送信済み
                                            else
                                            {
                                                Telop = LatestBmp;
                                            }

                                            //Debug.Print("SendData : W={0},H={1}",Telop.Width,Telop.Height);
                                            graphics.DrawImage(Telop, 0, 0, 1920, 1080);
                                        }
                                    }
                                    //OFF要求（NEXTが存在しない場合が該当）
                                    else
                                    {
                                        //OFF要求
                                        PstOffQueue.TryDequeue(out _);

                                        //送信データをすべてクリアする
                                        NextData = new TelopSendInfo();
                                        SendIndex = 0;
                                        SendData.Clear();

                                        GC.Collect();

                                        //初期化フレームを送るため、処理なし
                                        LogWrite("Pst Data Clear");
                                    }


                                    //送信
                                    sendInstance.Send(videoFrame);

                                }
                                catch (Exception e)
                                {
                                    if (EndAppQueue.IsEmpty)
                                    {
                                        LogWrite("PstThreadProc Send Exception\n{0}", e.ToString());
                                    }
                                }

                            }
                        }
                    }
                }
            }
            catch (Exception e)
            {
                if (EndAppQueue.IsEmpty)
                {
                    LogWrite("PstThreadProc Exception\n{0}", e.ToString());
                }
            }

            LogWrite("PstThreadProc DeActivate");
        }

        private void UpdatePstStatus(bool st)
        {
            try
            {
                IsPstNeed.Set(true);

                Dispatcher.BeginInvoke(new Action(() =>
                {
                    if (st)
                    {

                    }
                    else
                    {

                    }
                }));


            }
            catch { }
        }

        #endregion

        #region 送信共通
        static void FillAudioBuffer(AudioFrame audioFrame, bool doTone)
        {
            // should never happen
            if (audioFrame.AudioBuffer == IntPtr.Zero)
                return;

            // temp space for floats
            float[] floatBuffer = new float[audioFrame.NumSamples];

            // make the tone or silence
            double cycleLength = (double)audioFrame.SampleRate / 1000.0;
            int sampleNumber = 0;
            for (int i = 0; i < audioFrame.NumSamples; i++)
            {
                double time = sampleNumber++ / cycleLength;
                floatBuffer[i] = doTone ? (float)(Math.Sin(2.0f * Math.PI * time) * 0.1) : 0.0f;
            }

            // fill each channel with our floats...
            for (int ch = 0; ch < audioFrame.NumChannels; ch++)
            {
                // scary pointer math ahead...
                // where does this channel start in the unmanaged buffer?
                IntPtr destStart = new IntPtr(audioFrame.AudioBuffer.ToInt64() + (ch * audioFrame.ChannelStride));

                // copy the float array into the channel
                Marshal.Copy(floatBuffer, 0, destStart, audioFrame.NumSamples);
            }
        }
        #endregion

        #region NEXTSET
        private void NextTouchEvent(object sender, KoumokuTouchEvArg arg)
        {
            try
            {
                int Koumoku = arg.KoumokuIndex;
                int Resource = arg.ResourceIndex;
                LogWrite("NextTouchEvent ->  No : {0} , Index : {1}", Koumoku, Resource);

                bool ValueFormat = true;
                //情報取得
                if (Koumoku >= RAWDATA.Count)
                {
                    LogWrite("Out of Index in Koumoku (RawDataNum : {0})", RAWDATA.Count);
                    ValueFormat = false;
                }

                if (Resource >= RAWDATA[Koumoku].Count)
                {
                    LogWrite("Out of Index in Resource (ResourceNum : {0})", RAWDATA[Koumoku].Count);
                    ValueFormat = false;
                }

                if (!ValueFormat)
                {
                    Dispatcher.BeginInvoke(new Action(() =>
                    {
                        MessageBox.Show("NEXTSETに失敗しました。", "NEXTSETエラー", MessageBoxButton.OK, MessageBoxImage.Error);
                    }));
                    return;
                }

                //PST送信につっこむ
                PstQueue.Enqueue(RAWDATA[Koumoku][Resource]);

                //過去のNEXTを取得
                NEXT_SELECT.Get(out int oldKoumoku, out int oldResource);

                //現NEXTを通常表示
                KOUMOKU_UI[oldKoumoku].RemoveNext(oldResource);

                //現在のOAを取得
                OA_SELECT.Get(out int nowOAKoumoku, out int nowOAResource);

                //現OAと新NEXTが一致
                if ((nowOAKoumoku == Koumoku) && (nowOAResource == Resource))
                {
                    //両方表示
                    KOUMOKU_UI[Koumoku].SetBoth(Resource);
                }
                else
                {
                    //新NEXTをNEXT表示
                    KOUMOKU_UI[Koumoku].SetNext(Resource);
                }


                //新NEXTにて情報更新
                NEXT_SELECT.Set(Koumoku,Resource);

                LogWrite("NEXT -> Koumoku={0} , Resource={1}", Koumoku, Resource);
                LogWrite("NextSet Success");

                //NEXTがない状態からの復帰を考慮
                Dispatcher.BeginInvoke(new Action(() =>
                {
                    Take_Button.IsEnabled = true;
                }));
                
            }
            catch (Exception e)
            {
                LogWrite("NextTouchEvent Exception\n{0}", e.ToString());
            }
            finally
            {
                Dispatcher.BeginInvoke(new Action(() =>
                {
                    ScrollBar.Focus();
                }));
            }
        }

        #endregion

        #region OA

        private void Take_Button_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                LogWrite("Take_Button_Click");

                //現在のOAを取得
                OA_SELECT.Get(out int nowOAKoumoku, out int nowOAResource);

                //現在のNEXTを取得
                NEXT_SELECT.Get(out int nowNextKoumoku, out int nowNextResource);

                //現在のOAを通常表示
                KOUMOKU_UI[nowOAKoumoku].RemoveOA(nowOAResource);

                //現在のNEXTを通常表示
                KOUMOKU_UI[nowNextKoumoku].RemoveNext(nowNextResource);

                //新OAは現在のNEXT
                int NewOAKoumoku = nowNextKoumoku;
                int NewOAResource = nowNextResource;

                //PGMにつっこむ
                PgmQueue.Enqueue(RAWDATA[NewOAKoumoku][NewOAResource]);

                //最新のOAをOA表示
                KOUMOKU_UI[NewOAKoumoku].SetOA(NewOAResource);

                //OA情報更新
                OA_SELECT.Set(NewOAKoumoku, NewOAResource);
                LogWrite("OA -> Koumoku={0} , Resource={1}", NewOAKoumoku, NewOAResource);

                //新OAの次の有効項目をNEXTにする
                int NewNextKoumoku = NewOAKoumoku;
                int NewNextResource = NewOAResource;
                bool IsExist = false;

                //新OA項目、または新OA項目以降の項目がNEXT対象
                for(int koumoku = NewOAKoumoku; koumoku < KOUMOKU_UI.Count;koumoku++)
                {
                    //新OA項目と同じ項目の場合は検索開始位置は新OAリソースの次のものとなる
                    if (koumoku == NewNextKoumoku)
                    {
                        if (KOUMOKU_UI[koumoku].SearchNewNext(NewOAResource + 1 , out int NewNextIndex))
                        {
                            NewNextKoumoku = koumoku;
                            NewNextResource = NewNextIndex;
                            IsExist = true;
                            break;
                        }
                    }
                    //新OA項目以降の項目の場合は0から検索
                    else
                    {
                        if (KOUMOKU_UI[koumoku].SearchNewNext(0, out int NewNextIndex))
                        {
                            NewNextKoumoku = koumoku;
                            NewNextResource = NewNextIndex;
                            IsExist = true;
                            break;
                        }
                    }
                }

                if (IsExist)
                {
                    //PST送信につっこむ
                    PstQueue.Enqueue(RAWDATA[NewNextKoumoku][NewNextResource]);

                    //新NEXTをNEXT表示
                    KOUMOKU_UI[NewNextKoumoku].SetNext(NewNextResource);

                    //NEXT情報更新
                    NEXT_SELECT.Set(NewNextKoumoku, NewNextResource);
                    LogWrite("NEXT -> Koumoku={0} , Resource={1}", NewNextKoumoku, NewNextResource);
                }
                else
                {
                    LogWrite("NEXT -> NONE");

                    Take_Button.IsEnabled = false;

                    PstOffQueue.Enqueue(true);
                }
            }
            catch(Exception ex)
            {
                LogWrite("Take_Button_Click Exception\n{0}",ex.ToString());
            }
            finally
            {

            }
        }

        #endregion

        #region OFF

        private void Off_Button_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                LogWrite("Off_Button_Click");

                PgmOffQueue.Enqueue(true);
            }
            catch (Exception ex)
            {
                LogWrite("Off_Button_Click Exception\n{0}", ex.ToString());
            }
        }
        #endregion


        #region その他機能
        private void Explore_Click(object sender, RoutedEventArgs e)
        {
            string dir = Environment.CurrentDirectory;
            System.Diagnostics.Process.Start("explorer.exe", dir);
        }

        #endregion

        #region ログ

        /// <summary>
        /// ログ書き込み
        /// </summary>
        /// <param name="fmt"></param>
        /// <param name="args"></param>
        public static void LogWrite(string fmt, params object[] args)
        {
            try
            {
                if (fmt == null) { return; }

                if (mSetting == null) return;

                if (mSetting.LogEnable == false) { return; }

                if (mLog == null)
                {
                    Debug.Print(fmt,args);
                    return;
                }

                mLog.LogWrite(fmt, args);
            }
            catch (Exception e)
            {
                Debug.Print("LogWrite Exception\n{0}", e.ToString());
            }
        }

        /// <summary>
        /// ログ書き込み
        /// </summary>
        /// <param name="fmt"></param>
        public static void LogWrite(string fmt)
        {
            try
            {
                if (fmt == null) { return; }

                if (mSetting == null) return;

                if (mSetting.LogEnable == false) { return; }

                if (mLog == null) 
                {
                    Debug.Print(fmt);
                    return; 
                }

                mLog.LogWrite(fmt);
            }
            catch (Exception e)
            {
                Debug.Print("LogWrite Exception\n{0}", e.ToString());
            }
        }

        #endregion
    }
}
