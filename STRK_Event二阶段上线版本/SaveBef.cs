using Dapper;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;
using System.Xml;
using System.Xml.Linq;
using UFIDA.U8.MomServiceCommon;
using UFIDA.U8.Portal.Common.Core;
using static System.Windows.Forms.VisualStyles.VisualStyleElement.StartPanel;

namespace STRK_Event
{
    public class SaveBef
    {
        //public bool XMl(ref MSXML2.IXMLDOMDocument2 head, ref MSXML2.IXMLDOMDocument2 body, ref string errmsg)
        //{
        //MessageBox.Show(head.xml);
        //    MessageBox.Show(body.xml);
        //    return false;
        //}

        public bool QGDSaveBefore(ref MSXML2.IXMLDOMDocument2 head, ref MSXML2.IXMLDOMDocument2 body, ref string errmsg)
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
                    XmlNode xn_body = doc_body.SelectSingleNode("//rs:data", xnm1);
                    var headitem = head.selectSingleNode("//z:row").attributes;

                    //string KFFieldName = conn.Query<string>("select FieldName from VoucherItems where TableName='PU_AppVouch_extradefine' and CardFormula1='库房'", "").FirstOrDefault().ToLower();
                    //string KFname = headitem.getNamedItem(KFFieldName).text;
                    //if (!conn.Query<string>(@"select 1 from UFSystem..STRK_AccWarehouse left join Warehouse on Warehouse.cWhCode=Whcode where AccCode=@AccCode and cwhname=@KFname", new { AccCode = login.get_cAcc_Id(), KFname }).Any())
                    //{
                    //    return true;
                    //}
                    List<StagnantDataModel> filters = new List<StagnantDataModel>();
                    ThisU8Login login1 = new ThisU8Login();
                    login1.accId = login.get_cAcc_Id();
                    login1.sDate = login.CurDate.ToString();
                    login1.user = login.cUserId;
                    login1.pwd = login.cUserPassWord;
                    login1.userName = login.cUserName;
                    //string DBCodeFieldName = conn.Query<string>("select FieldName from VoucherItems where TableName='PU_AppVouchs_extradefine' and CardFormula1='调拨单号'", "").FirstOrDefault().ToLower();
                    //string DBQtyFieldName = conn.Query<string>("select FieldName from VoucherItems where TableName='PU_AppVouchs_extradefine' and CardFormula1='调拨数量'", "").FirstOrDefault().ToLower();
                    //string cIWhCode = conn.Query<string>("select cWhCode from Warehouse where cWhName=@KFname ", new { KFname }).FirstOrDefault();
                    for (int i = 0; i < xn_body.ChildNodes.Count; i++)
                    {
                        XmlAttributeCollection item = xn_body.ChildNodes[i].Attributes;
                        string editprop = item.GetNamedItem("editprop") == null ? string.Empty : item.GetNamedItem("editprop").Value;
                        if (editprop=="D")
                        {
                            continue;
                        }
                        string cInvCode = item.GetNamedItem("cinvcode") == null ? string.Empty : item.GetNamedItem("cinvcode").Value;
                        //string qgQty = item.GetNamedItem("fquantity") == null ? string.Empty : item.GetNamedItem("fquantity").Value;
                        //string irowno = item.GetNamedItem("ivouchrowno") == null ? string.Empty : item.GetNamedItem("ivouchrowno").Value;
                        //string cInvName = item.GetNamedItem("cinvname") == null ? string.Empty : item.GetNamedItem("cinvname").Value;
                        //string cInvStd = item.GetNamedItem("cinvstd") == null ? string.Empty : item.GetNamedItem("cinvstd").Value;
                        //string KfName = item.GetNamedItem(KFFieldName) == null ? string.Empty : item.GetNamedItem(KFFieldName).Value;
                        filters.Add(new StagnantDataModel
                        {
                            cInvCode = cInvCode,
                            //qgQty = qgQty,
                            //iRow = irowno,
                            //cInvName= cInvName,
                            //cInvStd= cInvStd,
                            //cIWhCode = cIWhCode,
                            //cIWhName= KfName
                        });
                    }
                    List<TransferRetrun> outRetrun = new List<TransferRetrun>();

                    bool allow = ShowStagnantDialog(filters, login1, out string refuseReason, out bool apiCallFailed, out outRetrun);

                    //if (outRetrun.Count > 0)
                    //{
                    //    foreach (var item in outRetrun)
                    //    {
                    //        for (int i = 0; i < xn_body.ChildNodes.Count; i++)
                    //        {
                    //            XmlAttributeCollection XGBody = xn_body.ChildNodes[i].Attributes;
                    //            string irowno = XGBody.GetNamedItem("ivouchrowno") == null ? string.Empty : XGBody.GetNamedItem("ivouchrowno").Value;
                    //            //string cInvCode = XGBody.GetNamedItem("cinvcode") == null ? string.Empty : XGBody.GetNamedItem("cinvcode").Value;
                    //            //string qgQty = XGBody.GetNamedItem("fquantity") == null ? string.Empty : XGBody.GetNamedItem("fquantity").Value;

                    //            if (item.iRow == irowno)
                    //            {
                    //                XGBody.GetNamedItem("editprop").Value = "M";
                    //                XGBody.GetNamedItem("fquantity").Value = (item.DbQty).ToString();
                    //                //XGBody.GetNamedItem("ireceivednum").Value =item.DbQty.ToString();                                    
                    //                if (XGBody.GetNamedItem(DBCodeFieldName) is null)
                    //                {
                    //                    XmlNode file = doc_body.CreateAttribute(DBCodeFieldName);
                    //                    file.InnerText = item.DBcode.ToString();
                    //                    xn_body.ChildNodes[i].Attributes.SetNamedItem(file);
                    //                }
                    //                else
                    //                {
                    //                    XGBody.GetNamedItem(DBCodeFieldName).Value = item.DBcode.ToString();
                    //                }
                    //            }
                    //        }
                    //    }
                    //    body.loadXML(doc_body.InnerXml);

                    //    return true;
                    //}
                    //else
                    if (apiCallFailed)
                    {
                        return true; // 接口失败不阻塞保存
                    }
                    else if (allow)
                    {
                        return true; // 接口失败不阻塞保存
                    }

                    if (refuseReason == "用户取消操作")
                    {
                        errmsg = "取消保存";
                        return false;
                    }
                    string DefReason = conn.Query<string>("select FieldName from VoucherItems where TableName='PU_AppVouch_extradefine' and CardFormula1='请购理由'", "").FirstOrDefault().ToLower();
                    var chdefine5Node = headitem.getNamedItem(DefReason);
                    if (chdefine5Node == null)
                    {
                        var newAttr = head.createAttribute(DefReason);
                        newAttr.text = refuseReason;
                        headitem.setNamedItem(newAttr);
                    }
                    else
                    {
                        chdefine5Node.text = refuseReason;
                    }
                    return true;
                }
            }
            catch (Exception ee)
            {
                MessageBox.Show(ee.Message + "\r\n" + ee.StackTrace);
                return true;
            }
        }





        public bool QGDAduitBefore(ref MSXML2.IXMLDOMDocument2 head, ref MSXML2.IXMLDOMDocument2 body, ref string errmsg)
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
                    XmlNode xn_body = doc_body.SelectSingleNode("//rs:data", xnm1);
                    var headitem = head.selectSingleNode("//z:row").attributes;
                    string DBCodeFieldName = conn.Query<string>("select FieldName from VoucherItems where TableName='PU_AppVouchs_extradefine' and CardFormula1='调拨单号'", "").FirstOrDefault().ToLower();
                   List<string> DBCodes = new List<string>();
                    for (int i = 0; i < xn_body.ChildNodes.Count; i++)
                    {
                        XmlAttributeCollection item = xn_body.ChildNodes[i].Attributes;
                        string DBCode = item.GetNamedItem(DBCodeFieldName) == null ? string.Empty : item.GetNamedItem(DBCodeFieldName).Value;
                        DBCodes.Add(DBCode);
                    }
                    // ✅ 去重（保留顺序，去掉重复）
                    DBCodes = DBCodes.Where(c => !string.IsNullOrEmpty(c)) .Distinct().ToList();
                    // 查询数据库已存在的调拨单号
                    var cTVCodes = conn.Query<string>(
                        "select cTVCode from TransVouch where cTVCode in @DBCodes",
                       new { DBCodes = DBCodes.ToArray() }
                    ).ToList();                    // 如果存在，提示并阻止
                    if (cTVCodes.Count > 0)
                    {
                        string existCodes = string.Join("，", cTVCodes.ToArray()); // 中文逗号分隔
                        errmsg=  $"该请购已生成了已下调拨单，请删除后再弃审：\r\n{existCodes}";
                        return false;
                    }
                    else
                    {
                        return true;
                    }
                }
            }
            catch (Exception ee)
            {
                MessageBox.Show(ee.Message + "\r\n" + ee.StackTrace);
                return true;
            }
        }

        private static bool ShowStagnantDialog(List<StagnantDataModel> materialItems, ThisU8Login u8Login, out string reason, out bool apiCallFailed,out List<TransferRetrun> outRetrun)
        {
            reason = string.Empty;
            apiCallFailed = false;
            using (StagnantWarningForm form = new StagnantWarningForm(materialItems, u8Login, out outRetrun))
            {
                DialogResult dialogResult = form.ShowDialog();
                apiCallFailed = form.ApiCallFailed;

                if (apiCallFailed || !form.HasData)
                {
                    return true;
                }

                if (dialogResult == DialogResult.Yes)
                {
                    return true;
                }

                if (dialogResult == DialogResult.No)
                {
                    reason = form.RefuseReason;
                    return false;
                }

                reason = "用户取消操作";
                return false;
            }
        }
    }
}