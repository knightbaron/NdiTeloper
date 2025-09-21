using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Serialization;

namespace NdiTeloperApp
{
    [XmlType("Setting")]
    public class Setting
    {
        /// <summary>ログ出力設定</summary>
        [XmlElement("LogEnable")]
        public bool LogEnable { get; set; } = false;

        /// <summary>ログ出力先</summary>
        [XmlElement("LogDir")]
        public string LogDir { get; set; } = string.Empty;

        /// <summary>PGM NDI出力名称</summary>
        [XmlElement("SendPgmName")]
        public string SendPgmName { get; set; } = string.Empty;

        /// <summary>PST NDI出力名称</summary>
        [XmlElement("SendPstName")]
        public string SendPstName { get; set; } = string.Empty;
    }



    [XmlType("BangumiSetting")]
    public class BangumiSetting
    {
        /// <summary>番組名</summary>
        [XmlElement("Title")]
        public string Title { get; set; } = String.Empty;

        /// <summary>項目一覧</summary>
        [XmlElement("KoumokuSetting")]
        public List<KoumokuSetting> Koumoku { get; set; } = new List<KoumokuSetting>();
    }

    [XmlType("KoumokuSetting")]
    public class KoumokuSetting
    {
        /// <summary>項目名</summary>
        [XmlElement("Title")]
        public string Title { get; set; } = String.Empty;

        /// <summary>項目内素材一覧</summary>
        [XmlElement("ResourceSetting")]
        public List<ResourceSetting> Resoruces { get; set; } = new List<ResourceSetting>();
    }


    [XmlType("ResourceSetting")]
    public class ResourceSetting
    {
        /// <summary>表示名称</summary>
        [XmlElement("Title")]
        public string Title { get; set; } = String.Empty;

        /// <summary>保存箇所</summary>
        [XmlElement("FolderPath")]
        public string FolderPath { get; set; } = String.Empty;
    }
}
