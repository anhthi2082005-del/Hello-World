using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Mechanical;
using Autodesk.Revit.DB.Structure;
using Autodesk.Revit.UI;
using Autodesk.Revit.UI.Selection;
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

            Document doc = uidoc.Document;
            Selection selElement = uidoc.Selection; // Cần chọn đối tượng trước
            ICollection<ElementId> selectedIds = selElement.GetElementIds();

            if (selectedIds.Count == 0)
            {
                MessageBox.Show("Vui lòng chọn ít nhất một đối tượng trước khi chạy lệnh!");
                return Result.Cancelled;
            }

            StringBuilder strTemp = new StringBuilder();
            foreach (ElementId eleId in selectedIds)
            {
                Element? elem = doc.GetElement(eleId);
                if (elem == null || elem.Category == null)
                    continue;

                string categoryName = elem.Category.Name;
                strTemp.AppendLine("Đây là đối tượng " + categoryName);

                if (categoryName == "Walls" || categoryName == "Structural Columns" ||
                    categoryName == "Structural Framing" || categoryName == "Doors" ||
                    categoryName == "Windows")
                {
                    strTemp.AppendLine(getCoordinateString(elem));
                }
            }

            MessageBox.Show(strTemp.ToString());
            return Result.Succeeded;
        }

        private string getCoordinateString(Element elem)
        {
            string position = "default";

            if (elem.Location is LocationPoint locationPoint)
            {
                XYZ point = locationPoint.Point;
                position = "Point: " + point.ToString();
            }
            else if (elem.Location is LocationCurve locationCurve && locationCurve.Curve != null && locationCurve.Curve.IsBound)
            {
                Curve curve = locationCurve.Curve;
                XYZ startPoint = curve.GetEndPoint(0);
                XYZ endPoint = curve.GetEndPoint(1);
                position = "Start Point: " + startPoint.ToString() + "\nEnd Point: " + endPoint.ToString();
            }

            return position;
        }
    }
}
