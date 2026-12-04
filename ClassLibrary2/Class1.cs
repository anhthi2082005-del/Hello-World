using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using Autodesk.Revit.UI.Selection;
using System;
using System.Collections.Generic;
using System.Text;
using System.Windows.Forms;

namespace ClassLibrary2
{
    [Autodesk.Revit.Attributes.Transaction(Autodesk.Revit.Attributes.TransactionMode.Manual)]
    public class Class1 : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            UIDocument? uidoc = commandData.Application.ActiveUIDocument;
            if (uidoc == null)
            {
                MessageBox.Show("Vui lòng mở một dự án Revit trước khi chạy lệnh!");
                return Result.Cancelled;
            }

            ICollection<ElementId> ids = uidoc.Selection.GetElementIds();
            if (ids.Count == 0)
            {
                MessageBox.Show("Vui lòng chọn ít nhất một đối tượng trước khi chạy lệnh!");
                return Result.Cancelled;
            }

            Document doc = uidoc.Document;
            StringBuilder sb = new StringBuilder();

            try
            {
                using (Transaction trans = new Transaction(doc, "Move selected elements"))
                {
                    trans.Start();
                    XYZ translationVector = new XYZ(10, 10, 0);

                    foreach (ElementId elemId in ids)
                    {
                        Element? elem = doc.GetElement(elemId);
                        if (elem != null)
                        {
                            sb.AppendLine(moveElement(doc, elem, translationVector));
                        }
                    }

                    trans.Commit();
                }

                MessageBox.Show(sb.ToString());
                return Result.Succeeded;
            }
            catch (Exception ex)
            {
                message = ex.Message;
                return Result.Failed;
            }
        }

        private string moveElement(Document doc, Element elem, XYZ translationVector)
        {
            StringBuilder sb = new StringBuilder(); // Ghi lại thông tin chuyển đổi
            LocationPoint? ptLocation = null;
            LocationCurve? lineLocation = null;

            if (elem is FamilyInstance fm)
            {
                ptLocation = fm.Location as LocationPoint;
                lineLocation = fm.Location as LocationCurve;
            }
            else if (elem is Wall wall)
            {
                lineLocation = wall.Location as LocationCurve;
            }
            else
            {
                ptLocation = elem.Location as LocationPoint;
                lineLocation = elem.Location as LocationCurve;
            }

            if (ptLocation != null) // Đối tượng dạng điểm (Column, Door, Window...)
            {
                XYZ oldPlace = ptLocation.Point;
                ptLocation.Move(translationVector);
                XYZ newPlace = ptLocation.Point;

                sb.AppendLine("Tọa độ TRƯỚC KHI dịch chuyển:");
                sb.AppendLine(oldPlace.ToString());
                sb.AppendLine("Tọa độ SAU KHI dịch chuyển:");
                sb.AppendLine(newPlace.ToString());
            }
            else if (lineLocation != null) // Đối tượng dạng đường (Wall, Beam...)
            {
                Curve oldCurve = lineLocation.Curve;
                XYZ oldPlace1 = oldCurve.GetEndPoint(0);
                XYZ oldPlace2 = oldCurve.GetEndPoint(1);

                lineLocation.Move(translationVector);

                Curve newCurve = lineLocation.Curve;
                XYZ newPlace1 = newCurve.GetEndPoint(0);
                XYZ newPlace2 = newCurve.GetEndPoint(1);

                sb.AppendLine("Tọa độ của điểm start point TRƯỚC KHI di chuyển:");
                sb.AppendLine(oldPlace1.ToString());
                sb.AppendLine("Tọa độ của điểm start point SAU KHI di chuyển:");
                sb.AppendLine(newPlace1.ToString());

                sb.AppendLine("Tọa độ của điểm end point TRƯỚC KHI di chuyển:");
                sb.AppendLine(oldPlace2.ToString());
                sb.AppendLine("Tọa độ của điểm end point SAU KHI di chuyển:");
                sb.AppendLine(newPlace2.ToString());
            }
            else
            {
                sb.AppendLine($"Đối tượng {elem.Name} (ID: {elem.Id}) không hỗ trợ dịch chuyển bằng LocationPoint/LocationCurve.");
            }

            return sb.ToString();
        }
    }
}
