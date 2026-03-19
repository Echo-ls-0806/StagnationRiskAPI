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
using UFIDA.U8.MomServiceCommon;
using UFIDA.U8.Portal.Common.Core;
using static System.Windows.Forms.VisualStyles.VisualStyleElement.StartPanel;

namespace STRK_Event
{
    public class SaveBef
    {
        public bool XMl(ref MSXML2.IXMLDOMDocument2 head, ref MSXML2.IXMLDOMDocument2 body, ref string errmsg)
        {
        MessageBox.Show(head.xml);
            MessageBox.Show(body.xml);
            return false;
        }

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
                    List<StagnantDataModel> filters = new List<StagnantDataModel>();
                    ThisU8Login login1 = new ThisU8Login();
                    login1.accId = login.get_cAcc_Id();
                    login1.sDate = login.CurDate.ToString();
                    login1.user = login.cUserId;
                    login1.pwd = login.cUserPassWord;
                    login1.userName = login.cUserName;
                    for (int i = 0; i < xn_body.ChildNodes.Count; i++)
                    {
                        XmlAttributeCollection item = xn_body.ChildNodes[i].Attributes;
                        string cInvCode = item.GetNamedItem("cinvcode") == null ? string.Empty : item.GetNamedItem("cinvcode").Value;
                        string qgQty = item.GetNamedItem("fquantity") == null ? string.Empty : item.GetNamedItem("fquantity").Value;
                        string irowno = item.GetNamedItem("ivouchrowno") == null ? string.Empty : item.GetNamedItem("ivouchrowno").Value;
                        string cInvName = item.GetNamedItem("cinvname") == null ? string.Empty : item.GetNamedItem("cinvname").Value;
                        string cInvStd = item.GetNamedItem("cinvstd") == null ? string.Empty : item.GetNamedItem("cinvstd").Value;
                        string cbdefine1 = item.GetNamedItem("cbdefine1") == null ? string.Empty : item.GetNamedItem("cbdefine1").Value;
                        
                        filters.Add(new StagnantDataModel
                        {
                            cInvCode = cInvCode,
                            qgQty = qgQty,
                            iRow = irowno,
                            cInvName= cInvName,
                            cInvStd= cInvStd,
                            cbdefine1 = cbdefine1,
                        });
                    }
                    List<TransferRetrun> outRetrun = new List<TransferRetrun>();

                    bool allow = ShowStagnantDialog(filters, login1, out string refuseReason, out bool apiCallFailed, out outRetrun);

                    if (outRetrun.Count > 0)
                    {
                        foreach (var item in outRetrun)
                        {
                            for (int i = 0; i < xn_body.ChildNodes.Count; i++)
                            {
                                XmlAttributeCollection XGBody = xn_body.ChildNodes[i].Attributes;
                                string irowno = XGBody.GetNamedItem("ivouchrowno") == null ? string.Empty : XGBody.GetNamedItem("ivouchrowno").Value;
                                string cInvCode = XGBody.GetNamedItem("cinvcode") == null ? string.Empty : XGBody.GetNamedItem("cinvcode").Value;
                                string qgQty = XGBody.GetNamedItem("fquantity") == null ? string.Empty : XGBody.GetNamedItem("fquantity").Value;
                                if (item.iRow == irowno)
                                {
                                    if (decimal.Parse(qgQty) - item.DbQty > 0)
                                    {
                                        XGBody.GetNamedItem("fquantity").Value = (decimal.Parse(qgQty) - item.DbQty).ToString();
                                    }
                                    else
                                    {
                                        XGBody.GetNamedItem("editprop").Value = "D";
                                    }
                                }
                            }
                        }
                        body.loadXML(doc_body.InnerXml);

                        return true;
                    }
                    else if (apiCallFailed)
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