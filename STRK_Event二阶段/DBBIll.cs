using Dapper;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Text;
using System.Windows.Forms;
using System.Xml;
using U8Login;
using UFIDA.U8.MomServiceCommon;
using UFIDA.U8.Portal.Common.Core;

namespace STRK_Event
{
    public class DBBIll
    {
        string Api = "http://172.16.0.66:9055";
        public class AdjustFrozenRequest
        {
            public string AccCode { get; set; }
            public string ctvcode { get; set; }
            public string Type { get; set; }
        }
        public bool DBDSaveAfter(ref MSXML2.IXMLDOMDocument2 head, ref MSXML2.IXMLDOMDocument2 body, ref string errmsg)
        {
            errmsg = "";
            try
            {
                MomCallContextCache envCtxCache1 = new MomCallContextCache();
                U8Login.clsLogin login = (U8Login.clsLogin)envCtxCache1.CurrentMomCallContext.U8Login;
                using (IDbConnection conn = new SqlConnection(login.UFDataConnstringForNet))
                {
                    XmlDocument doc_body = new XmlDocument();
                    doc_body.LoadXml(body.xml);
                    XmlNamespaceManager xnm1 = new XmlNamespaceManager(doc_body.NameTable);
                    xnm1.AddNamespace("rs", "urn:schemas-microsoft-com:rowset");
                    XmlNode xn_body;
                    xn_body = doc_body.SelectSingleNode("//rs:data", xnm1);
                    var headitem = head.selectSingleNode("//z:row").attributes;
                    var ctvcode = headitem.getNamedItem("ctvcode") is null ? string.Empty : headitem.getNamedItem("ctvcode").text;     
                    var input =new AdjustFrozenRequest();
                    input.AccCode=login.get_cAcc_Id();
                    input.ctvcode= ctvcode;
                    input.Type = "保存";
                    var apiUrl = "/api/DzReport/DBDApi";
                    var retDate = NotifyPost(JsonConvert.SerializeObject(input), Api+apiUrl);
                }
                return true;
            }
            catch (Exception ee)
            {
                MessageBox.Show(ee.Message + ee.StackTrace);
                return true;
            }
        }
        public bool DBDDelAfter(ref MSXML2.IXMLDOMDocument2 head, ref MSXML2.IXMLDOMDocument2 body, ref string errmsg)
        {
            errmsg = "";
            try
            {
                MomCallContextCache envCtxCache1 = new MomCallContextCache();
                U8Login.clsLogin login = (U8Login.clsLogin)envCtxCache1.CurrentMomCallContext.U8Login;
                using (IDbConnection conn = new SqlConnection(login.UFDataConnstringForNet))
                {
                    XmlDocument doc_body = new XmlDocument();
                    doc_body.LoadXml(body.xml);
                    XmlNamespaceManager xnm1 = new XmlNamespaceManager(doc_body.NameTable);
                    xnm1.AddNamespace("rs", "urn:schemas-microsoft-com:rowset");
                    XmlNode xn_body;
                    xn_body = doc_body.SelectSingleNode("//rs:data", xnm1);
                    var headitem = head.selectSingleNode("//z:row").attributes;
                    var ctvcode = headitem.getNamedItem("ctvcode") is null ? string.Empty : headitem.getNamedItem("ctvcode").text;
                    var input = new AdjustFrozenRequest();
                    input.AccCode = login.get_cAcc_Id();
                    input.ctvcode = ctvcode;
                    input.Type = "删除";
                    var apiUrl = "/api/DzReport/DBDApi";
                    var retDate = NotifyPost(JsonConvert.SerializeObject(input), Api + apiUrl);
                }
                return true;
            }
            catch (Exception ee)
            {
                MessageBox.Show(ee.Message + ee.StackTrace);
                return true;
            }
        }
        public bool DBDAduitAfter(ref MSXML2.IXMLDOMDocument2 head, ref MSXML2.IXMLDOMDocument2 body, ref string errmsg)
        {
            errmsg = "";
            try
            {
                MomCallContextCache envCtxCache1 = new MomCallContextCache();
                U8Login.clsLogin login = (U8Login.clsLogin)envCtxCache1.CurrentMomCallContext.U8Login;
                using (IDbConnection conn = new SqlConnection(login.UFDataConnstringForNet))
                {
                    XmlDocument doc_body = new XmlDocument();
                    doc_body.LoadXml(body.xml);
                    XmlNamespaceManager xnm1 = new XmlNamespaceManager(doc_body.NameTable);
                    xnm1.AddNamespace("rs", "urn:schemas-microsoft-com:rowset");
                    XmlNode xn_body;
                    xn_body = doc_body.SelectSingleNode("//rs:data", xnm1);
                    var headitem = head.selectSingleNode("//z:row").attributes;
                    var ctvcode = headitem.getNamedItem("ctvcode") is null ? string.Empty : headitem.getNamedItem("ctvcode").text;
                    var input = new AdjustFrozenRequest();
                    input.AccCode = login.get_cAcc_Id();
                    input.ctvcode = ctvcode;
                    input.Type = "审核";
                    var apiUrl = "/api/DzReport/DBDApi";
                    var retDate = NotifyPost(JsonConvert.SerializeObject(input), Api + apiUrl);
                }
                return true;
            }
            catch (Exception ee)
            {
                MessageBox.Show(ee.Message + ee.StackTrace);
                return true;
            }
        }
        public bool DBDunAduitAfter(ref MSXML2.IXMLDOMDocument2 head, ref MSXML2.IXMLDOMDocument2 body, ref string errmsg)
        {
            errmsg = "";
            try
            {
                MomCallContextCache envCtxCache1 = new MomCallContextCache();
                U8Login.clsLogin login = (U8Login.clsLogin)envCtxCache1.CurrentMomCallContext.U8Login;
                using (IDbConnection conn = new SqlConnection(login.UFDataConnstringForNet))
                {
                    XmlDocument doc_body = new XmlDocument();
                    doc_body.LoadXml(body.xml);
                    XmlNamespaceManager xnm1 = new XmlNamespaceManager(doc_body.NameTable);
                    xnm1.AddNamespace("rs", "urn:schemas-microsoft-com:rowset");
                    XmlNode xn_body;
                    xn_body = doc_body.SelectSingleNode("//rs:data", xnm1);
                    var headitem = head.selectSingleNode("//z:row").attributes;
                    var ctvcode = headitem.getNamedItem("ctvcode") is null ? string.Empty : headitem.getNamedItem("ctvcode").text;
                    var input = new AdjustFrozenRequest();
                    input.AccCode = login.get_cAcc_Id();
                    input.ctvcode = ctvcode;
                    input.Type = "弃审";
                    var apiUrl = "/api/DzReport/DBDApi";
                    var retDate = NotifyPost(JsonConvert.SerializeObject(input), Api + apiUrl);
                }
                return true;
            }
            catch (Exception ee)
            {
                MessageBox.Show(ee.Message + ee.StackTrace);
                return true;
            }
        }
        public string NotifyPost(string input, string url)
        {
            string errRow = "";
            try
            {
                var request = (HttpWebRequest)WebRequest.Create(url);
                request.Method = "POST";
                request.Accept = "application/json";
                request.ContentType = "application/json";
                var byteData = Encoding.UTF8.GetBytes(input);
                var length = byteData.Length;
                request.ContentLength = length;
                var writer = request.GetRequestStream();
                writer.Write(byteData, 0, length);
                writer.Close();
                //MessageBox.Show(JsonConvert.SerializeObject(input));
                //接收数据
                var response = (HttpWebResponse)request.GetResponse();
                var responseString = new StreamReader(response.GetResponseStream(), Encoding.GetEncoding("utf-8")).ReadToEnd();
                return responseString;
            }
            catch (WebException ex)
            {
                //var response = (HttpWebResponse)ex.Response;
                //var responseString = new StreamReader(response.GetResponseStream(), Encoding.GetEncoding("utf-8")).ReadToEnd();
                //return responseString;
                //input.data = JsonConvert.SerializeObject(input.data).ToString().Replace("'", "雪迪龙");
                //Log(sql, "接口错误信息",JsonConvert.SerializeObject(input), ee.Message, errRow);
                MessageBox.Show("??????????" + ex.Message + "errRow:" + errRow + input);
                return ex.ToString();
            }
        }
    }
}
