using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;
using System.Xml;
using Dapper;
using UFIDA.U8.MomServiceCommon;

namespace STRK_Event
{
    public class SaveBef
    {
        public bool xml(ref MSXML2.IXMLDOMDocument2 head, ref MSXML2.IXMLDOMDocument2 body, ref string errmsg)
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

                    // .NET 3.5 兼容：自定义空值判断
                    bool IsBlank(string value)
                    {
                        return value == null || value.Trim().Length == 0;
                    }

                    var headitem = head.selectSingleNode("//z:row").attributes;

                    List<FilterItem> filters = new List<FilterItem>();
                    for (int i = 0; i < xn_body.ChildNodes.Count; i++)
                    {
                        XmlAttributeCollection item = xn_body.ChildNodes[i].Attributes;
                        string cinvcode = item.GetNamedItem("cinvcode") == null ? string.Empty : item.GetNamedItem("cinvcode").Value;
                        string fquantity = item.GetNamedItem("fquantity") == null ? string.Empty : item.GetNamedItem("fquantity").Value;

                        if (!IsBlank(cinvcode))
                        {
                            filters.Add(new FilterItem { MaterialCode = cinvcode.Trim(), FQuantity = fquantity.Trim() });
                        }
                    }

                    if (filters.Count == 0)
                        return true;

                    List<List<string>> materialItems = filters
                        .Where(f => !string.IsNullOrEmpty(f.MaterialCode))
                        .Select(f => new List<string> { f.MaterialCode, NormalizeQuantity(f.FQuantity) })
                        .ToList();

                    bool apiCallFailed;
                    string refuseReason;
                    bool allow = ShowStagnantDialog(materialItems, out refuseReason, out apiCallFailed);

                    if (apiCallFailed)
                    {
                        return true; // 接口失败不阻塞保存
                    }

                    if (allow)
                    {
                        return true;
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

        private class FilterItem
        {
            public string cwhname { get; set; }
            public string MaterialCode { get; set; }
            public string FQuantity { get; set; }
        }

        private static string NormalizeQuantity(string quantity)
        {
            decimal value;
            return decimal.TryParse(quantity, NumberStyles.Any, CultureInfo.InvariantCulture, out value)
                ? value.ToString(CultureInfo.InvariantCulture)
                : "0";
        }

        private static bool ShowStagnantDialog(List<List<string>> materialItems, out string reason, out bool apiCallFailed)
        {
            reason = string.Empty;
            apiCallFailed = false;

            using (StagnantWarningForm form = new StagnantWarningForm(materialItems))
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