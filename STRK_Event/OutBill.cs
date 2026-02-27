using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Data;
using System.Linq;
using System.Text;
using System.Xml;
using UFIDA.U8.MomServiceCommon;
using Dapper;
using System.Windows.Forms;
using U8Login;
using System.Reflection;
using Newtonsoft.Json;
using System.Drawing;

namespace STRK_Event
{
    public class OutBill
    {
        public bool AuditAfter(ref MSXML2.IXMLDOMDocument2 head, ref MSXML2.IXMLDOMDocument2 body, ref string errmsg)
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
                    var cvouchname = headitem.getNamedItem("cvouchname") is null ? string.Empty : headitem.getNamedItem("cvouchname").text;
                    var tableName = "";
                    if (cvouchname == "销售出库单")
                    {
                        tableName = "rdrecords32";
                    }
                    else if (cvouchname == "其他出库")
                    {
                        tableName = "rdrecords09";
                    }
                    else if (cvouchname == "材料出库")
                    {
                        tableName = "rdrecords11";
                    }
                    var kfFiedName = conn.Query<string>($"select FieldName from VoucherItems where TableName='{tableName}_extradefine' and CardFormula1='冻结扣减'", "").FirstOrDefault().ToLower();

                    var cwhcode = headitem.getNamedItem("cwhcode") is null ? string.Empty : headitem.getNamedItem("cwhcode").text;

                    for (int i = 0; i < xn_body.ChildNodes.Count; i++)
                    {
                        var item = xn_body.ChildNodes[i].Attributes;
                        var IsKj = item.GetNamedItem(kfFiedName) is null ? string.Empty : item.GetNamedItem(kfFiedName).Value;
                        var cinvcode = item.GetNamedItem("cinvcode") is null ? string.Empty : item.GetNamedItem("cinvcode").Value;
                        var iquanity = item.GetNamedItem("iquanity") is null ? string.Empty : item.GetNamedItem("iquanity").Value;
                        if (IsKj == "是")
                        {
                            conn.Execute(@"
                            use UFSystem
                            UPDATE inv 
                            SET inv.FrozenQty = iif(isnull(inv.FrozenQty,0)-@iquanity<0,0,isnull(inv.FrozenQty,0)-@iquanity)
                            FROM STRK_InvList inv 
                            LEFT JOIN STRK_AccWarehouse wh ON inv.STRK_AccWarehouseID = wh.ID
                            WHERE AccCode = @AccCode 
                            AND inv.InvCode =@cinvcode
                            AND wh.Whcode =@cwhcode;", new { AccCode=login.get_cAcc_Id(), cinvcode, iquanity, cwhcode });
                        }
                    }
                }
                return true;
            }
            catch (Exception ee)
            {
                MessageBox.Show(ee.Message + ee.StackTrace);
                return true;
            }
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
                    var cvouchname = headitem.getNamedItem("cvouchname") is null ? string.Empty : headitem.getNamedItem("cvouchname").text;
                    var tableName = "";
                    if (cvouchname == "销售出库单")
                    {
                        tableName = "rdrecords32";
                    }
                    else if (cvouchname == "其他出库")
                    {
                        tableName = "rdrecords09";
                    }
                    else if (cvouchname == "材料出库")
                    {
                        tableName = "rdrecords11";
                    }
                    var kfFiedName = conn.Query<string>($"select FieldName from VoucherItems where TableName='{tableName}_extradefine' and CardFormula1='是否冻结扣减'", "").FirstOrDefault().ToLower();

                    var cwhcode = headitem.getNamedItem("cwhcode") is null ? string.Empty : headitem.getNamedItem("cwhcode").text;

                    for (int i = 0; i < xn_body.ChildNodes.Count; i++)
                    {
                        var item = xn_body.ChildNodes[i].Attributes;
                        var IsKj = item.GetNamedItem(kfFiedName) is null ? string.Empty : item.GetNamedItem(kfFiedName).Value;
                        var cinvcode = item.GetNamedItem("cinvcode") is null ? string.Empty : item.GetNamedItem("cinvcode").Value;
                        var iquanity = item.GetNamedItem("iquanity") is null ? string.Empty : item.GetNamedItem("iquanity").Value;
                        if (IsKj == "是")
                        {
                            // 弃审后应把之前扣减的冻结数量恢复（加回）
                            conn.Execute(@"
                            use UFSystem
                            UPDATE inv 
                            SET inv.FrozenQty = isnull(inv.FrozenQty,0) + @iquanity
                            FROM STRK_InvList inv 
                            LEFT JOIN STRK_AccWarehouse wh ON inv.STRK_AccWarehouseID = wh.ID
                            WHERE AccCode = @AccCode 
                            AND inv.InvCode = @cinvcode
                            AND wh.Whcode = @cwhcode;", new { AccCode = login.get_cAcc_Id(), cinvcode, iquanity, cwhcode });
                        }
                    }
                }
                return true;
            }
            catch (Exception ee)
            {
                MessageBox.Show(ee.Message + ee.StackTrace);
                return true;
            }
        }
    }
}
