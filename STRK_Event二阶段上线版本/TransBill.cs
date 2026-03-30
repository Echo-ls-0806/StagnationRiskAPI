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
    public class OutBill
    {
        string Api = "http://172.16.0.66:9055";
        public class AdjustFrozenRequest
        {
            public string cBusType { get; set; }
            public string cCode { get; set; }
            public string AccCode { get; set; }
            public string CInvCode { get; set; }
            public decimal Quantity { get; set; }
            public string WarehouseCode { get; set; }
        }









        public bool AuditAfter(ref MSXML2.IXMLDOMDocument2 head, ref MSXML2.IXMLDOMDocument2 body, ref string errmsg)
        {
            return true;    
            //errmsg = "";
            //try
            //{
            //    MomCallContextCache envCtxCache1 = new MomCallContextCache();
            //    U8Login.clsLogin login = (U8Login.clsLogin)envCtxCache1.CurrentMomCallContext.U8Login;
            //    using (IDbConnection conn = new SqlConnection(login.UFDataConnstringForNet))
            //    {
            //        XmlDocument doc_body = new XmlDocument();
            //        doc_body.LoadXml(body.xml);
            //        XmlNamespaceManager xnm1 = new XmlNamespaceManager(doc_body.NameTable);
            //        xnm1.AddNamespace("rs", "urn:schemas-microsoft-com:rowset");
            //        XmlNode xn_body;
            //        xn_body = doc_body.SelectSingleNode("//rs:data", xnm1);
            //        var headitem = head.selectSingleNode("//z:row").attributes;
            //        var cwhcode = headitem.getNamedItem("cwhcode") is null ? string.Empty : headitem.getNamedItem("cwhcode").text;               
            //        if (!conn.Query<string>(@"select 1 from UFSystem..STRK_AccWarehouse where AccCode=@AccCode and whcode=@cwhcode", new { AccCode = login.get_cAcc_Id(), cwhcode }).Any())
            //        {
            //            return true;
            //        }
            //        var cbustype = headitem.getNamedItem("cbustype") is null ? string.Empty : headitem.getNamedItem("cbustype").text;
            //        if (cbustype== "调拨出库")
            //        {
            //            return true;
            //        }
            //        var cCode = headitem.getNamedItem("ccode") is null ? string.Empty : headitem.getNamedItem("ccode").text;
            //        var batchRequests = new List<AdjustFrozenRequest>();
            //        for (int i = 0; i < xn_body.ChildNodes.Count; i++)
            //        {
            //            var item = xn_body.ChildNodes[i].Attributes;
            //            var cinvcode = item.GetNamedItem("cinvcode") is null ? string.Empty : item.GetNamedItem("cinvcode").Value;
            //            var iquantityStr = item.GetNamedItem("iquantity") is null ? string.Empty : item.GetNamedItem("iquantity").Value;
            //            decimal qty = 0m;
            //            decimal.TryParse(iquantityStr, out qty);
            //            if (!string.IsNullOrEmpty(cinvcode) && qty != 0m)
            //            {
            //                batchRequests.Add(new AdjustFrozenRequest
            //                {
            //                    cBusType = cbustype,
            //                    cCode = cCode,
            //                    AccCode = login.get_cAcc_Id(),
            //                    CInvCode = cinvcode,
            //                    Quantity = qty,
            //                    WarehouseCode = cwhcode
            //                });
            //            }
            //        }
            //        var apiUrl = "/api/DzReport/AdjustFrozenBatch";
            //        var json = JsonConvert.SerializeObject(batchRequests);
            //        var retDate = NotifyPost(JsonConvert.SerializeObject(batchRequests), Api+apiUrl);
            //    }
            //    return true;
            //}
            //catch (Exception ee)
            //{
            //    MessageBox.Show(ee.Message + ee.StackTrace);
            //    return true;
            //}
        }

        public bool UnAuditAfter(ref MSXML2.IXMLDOMDocument2 head, ref MSXML2.IXMLDOMDocument2 body, ref string errmsg)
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

                    var cwhcode = headitem.getNamedItem("cwhcode") is null ? string.Empty : headitem.getNamedItem("cwhcode").text;
                
                    if (!conn.Query<string>(@"select 1 from UFSystem..STRK_AccWarehouse where AccCode=@AccCode and whcode=@cwhcode", new { AccCode = login.get_cAcc_Id(), cwhcode }).Any())
                    {
                        return true;
                    }
                    var cbustype = headitem.getNamedItem("cbustype") is null ? string.Empty : headitem.getNamedItem("cbustype").text;
                    if (cbustype == "调拨出库")
                    {
                        return true;
                    }
                    var cCode = headitem.getNamedItem("ccode") is null ? string.Empty : headitem.getNamedItem("ccode").text;

                    var batchRequests = new List<AdjustFrozenRequest>();
                    for (int i = 0; i < xn_body.ChildNodes.Count; i++)
                    {
                        var item = xn_body.ChildNodes[i].Attributes;
                        var cinvcode = item.GetNamedItem("cinvcode") is null ? string.Empty : item.GetNamedItem("cinvcode").Value;
                        var iquantityStr = item.GetNamedItem("iquantity") is null ? string.Empty : item.GetNamedItem("iquantity").Value;
                        decimal qty = 0m;
                        decimal.TryParse(iquantityStr, out qty);
                        if (!string.IsNullOrEmpty(cinvcode) && qty != 0m)
                        {
                            batchRequests.Add(new AdjustFrozenRequest
                            {
                                cBusType= cbustype,
                                cCode =cCode,
                                AccCode = login.get_cAcc_Id(),
                                CInvCode = cinvcode,
                                Quantity = qty,
                                WarehouseCode = cwhcode
                            });
                        }
                    }
                    var apiUrl = "/api/DzReport/unAdjustFrozenBatch";
                    var json = JsonConvert.SerializeObject(batchRequests);
                    var retDate = NotifyPost(JsonConvert.SerializeObject(batchRequests), Api + apiUrl);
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
