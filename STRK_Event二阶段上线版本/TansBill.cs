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
using System.Reflection.Emit;
using System.Text;
using System.Windows.Forms;
using System.Xml;
using U8Login;
using UFIDA.U8.MomServiceCommon;
using UFIDA.U8.Portal.Common.Core;

namespace STRK_Event
{
    public class TansBill
    {
        //string Api = "https://localhost:8443";
        string Api = "http://172.16.0.66:9055";
        public bool SaveDeleteEvent(ref MSXML2.IXMLDOMDocument2 head, ref MSXML2.IXMLDOMDocument2 body, ref string errmsg)
        {
            errmsg = ""; 
           string constr = "";
            try
            {
                MomCallContextCache envCtxCache1 = new MomCallContextCache();
                U8Login.clsLogin login = (U8Login.clsLogin)envCtxCache1.CurrentMomCallContext.U8Login;
                constr = login.UFDataConnstringForNet;
                using (IDbConnection conn = new SqlConnection(login.UFDataConnstringForNet))
                {
                    XmlDocument doc_body = new XmlDocument();
                    doc_body.LoadXml(body.xml);
                    XmlNamespaceManager xnm1 = new XmlNamespaceManager(doc_body.NameTable);
                    xnm1.AddNamespace("rs", "urn:schemas-microsoft-com:rowset");
                    XmlNode xn_body;
                    xn_body = doc_body.SelectSingleNode("//rs:data", xnm1);
                    var headitem = head.selectSingleNode("//z:row").attributes;
                    var cowhcode = headitem.getNamedItem("cowhcode") is null ? string.Empty : headitem.getNamedItem("cowhcode").text;
                    var ciwhcode = headitem.getNamedItem("ciwhcode") is null ? string.Empty : headitem.getNamedItem("ciwhcode").text;
                    var ctvcode = headitem.getNamedItem("ctvcode") is null ? string.Empty : headitem.getNamedItem("ctvcode").text;

                    string AccCode = login.get_cAcc_Id();
                    if (!conn.Query<string>(@"select 1 from UFSystem..STRK_AccWarehouse where AccCode=@AccCode and (whcode=@cowhcode or whcode=@ciwhcode )", new { AccCode, cowhcode, ciwhcode }).Any())
                    {
                        return true;
                    }
                    List<TransVouchFrozenRequest> transVouchlist = new List<TransVouchFrozenRequest>();
                    for (int i = 0; i < xn_body.ChildNodes.Count; i++)
                    {                     
                        XmlAttributeCollection item = xn_body.ChildNodes[i].Attributes;
                        string cInvCode = item.GetNamedItem("cinvcode") == null ? string.Empty : item.GetNamedItem("cinvcode").Value;
                        string itvquantity = item.GetNamedItem("itvquantity") == null ? string.Empty : item.GetNamedItem("itvquantity").Value;
                        string editprop = item.GetNamedItem("editprop") == null ? string.Empty : item.GetNamedItem("editprop").Value;
                        TransVouchFrozenRequest transVouch = new TransVouchFrozenRequest
                        {
                            cCode = ctvcode,
                            OperateType = editprop,
                            InvCode = cInvCode,
                            cowhcode = cowhcode,
                            ciwhcode= ciwhcode,
                            AccCode= AccCode,
                            Quantity =decimal.Parse(itvquantity)
                        };
                        transVouchlist.Add(transVouch);
                    }
                    var apiUrl = "/api/DzReport/SyncTransVouchFrozenQty";
                    var retDate = NotifyPost(JsonConvert.SerializeObject(transVouchlist), Api + apiUrl);
                }
                return true;
            }
            catch (Exception ee)
            {
                Log(constr, "出库单保存删除ERROR", ee.Message + ee.StackTrace, "", "");
                return true;
            }
        }

        public bool AduitUnAduitEvent(ref MSXML2.IXMLDOMDocument2 head, ref MSXML2.IXMLDOMDocument2 body, ref string errmsg)
        {
            errmsg = "";
            string constr = "";
            try
            {
                MomCallContextCache envCtxCache1 = new MomCallContextCache();
                U8Login.clsLogin login = (U8Login.clsLogin)envCtxCache1.CurrentMomCallContext.U8Login;
                constr= login.UFDataConnstringForNet;
                using (IDbConnection conn = new SqlConnection(login.UFDataConnstringForNet))
                {
                    XmlDocument doc_body = new XmlDocument();
                    doc_body.LoadXml(body.xml);
                    XmlNamespaceManager xnm1 = new XmlNamespaceManager(doc_body.NameTable);
                    xnm1.AddNamespace("rs", "urn:schemas-microsoft-com:rowset");
                    XmlNode xn_body;
                    xn_body = doc_body.SelectSingleNode("//rs:data", xnm1);
                    var headitem = head.selectSingleNode("//z:row").attributes;
                    var cowhcode = headitem.getNamedItem("cowhcode") is null ? string.Empty : headitem.getNamedItem("cowhcode").text;
                    var ciwhcode = headitem.getNamedItem("ciwhcode") is null ? string.Empty : headitem.getNamedItem("ciwhcode").text;
                    var ctvcode = headitem.getNamedItem("ctvcode") is null ? string.Empty : headitem.getNamedItem("ctvcode").text;
                    string AccCode = login.get_cAcc_Id();
                    var dnverifytime = headitem.getNamedItem("dnverifytime") is null ? string.Empty : headitem.getNamedItem("dnverifytime").text;
                    string OperateType = "Verify";
                    if (!string.IsNullOrEmpty(dnverifytime))
                    {
                        OperateType = "unVerify";
                    }
                    //Log(constr, "调拨单审核弃审", cowhcode+OperateType + ctvcode, "");
                    if (!conn.Query<string>(@"select 1 from UFSystem..STRK_AccWarehouse where AccCode=@AccCode and (whcode=@cowhcode or whcode=@ciwhcode )", new { AccCode, cowhcode, ciwhcode }).Any())
                    {
                        return true;
                    }

                    List<TransVouchFrozenRequest> transVouchlist = new List<TransVouchFrozenRequest>();
                    for (int i = 0; i < xn_body.ChildNodes.Count; i++)
                    {
                        XmlAttributeCollection item = xn_body.ChildNodes[i].Attributes;
                        string cInvCode = item.GetNamedItem("cinvcode") == null ? string.Empty : item.GetNamedItem("cinvcode").Value;
                        string itvquantity = item.GetNamedItem("itvquantity") == null ? string.Empty : item.GetNamedItem("itvquantity").Value;
                        TransVouchFrozenRequest transVouch = new TransVouchFrozenRequest
                        {
                            cCode= ctvcode,
                            OperateType = OperateType,
                            InvCode = cInvCode,
                            cowhcode = cowhcode,
                            ciwhcode = ciwhcode,
                            AccCode = AccCode,
                            Quantity = decimal.Parse(itvquantity)
                        };
                        transVouchlist.Add(transVouch);
                    }
                    var apiUrl = "/api/DzReport/SyncTransVouchVerifyFrozenQty";
                    var retDate = NotifyPost(JsonConvert.SerializeObject(transVouchlist), Api + apiUrl);
                }
                return true;
            }
            catch (Exception ee)
            {
                Log(constr, "出库单审核弃审ERROR", ee.Message + ee.StackTrace, "", "");
                return true;
            }
        }
        public static void Log(string connStr, string Method, string InputData, string ReturnData, string catchMsg = "")
        {
            InputData = InputData.Replace("'", "");
            ReturnData = ReturnData.Replace("'", "");
            try
            {
                using (IDbConnection conn = new SqlConnection(connStr))
                {
                    var sql = "INSERT INTO  UFSystem..[JY_LOGS] ( [Method], [InputData], [ReturnData], [DateTime], [CatchMsg] ) VALUES ('" + Method + "','" + InputData + "','" + ReturnData + "','" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "','" + catchMsg + "')";
                    conn.Execute(sql, "");
                }
            }
            catch (Exception ee)
            {
                //try
                //{
                //    FileStream stream = new FileStream(@"..\JY_LOG.txt", FileMode.OpenOrCreate);//fileMode指定是读取还是写入
                //    StreamWriter writer = new StreamWriter(stream);
                //    writer.WriteLine(ee.Message + ee.StackTrace);//写入一行，写完后会自动换行
                //    writer.Close();//释放内存
                //    stream.Close();//释放内存
                //}
                //catch (Exception)
                //{
                //    throw;
                //}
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
                throw ex;
                //var response = (HttpWebResponse)ex.Response;
                //var responseString = new StreamReader(response.GetResponseStream(), Encoding.GetEncoding("utf-8")).ReadToEnd();
                ////return responseString;
                ////input.data = JsonConvert.SerializeObject(input.data).ToString().Replace("'", "雪迪龙");
                ////Log(sql, "接口错误信息",JsonConvert.SerializeObject(input), ee.Message, errRow);
                //MessageBox.Show("??????????" + ex.Message + "errRow:" + errRow + input+ responseString);
                //return ex.ToString();
            }
        }
    }
}
