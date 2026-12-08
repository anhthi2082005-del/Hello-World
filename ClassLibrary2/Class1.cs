using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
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
            if (uidoc == null || uidoc.Document == null)
            {
                Autodesk.Revit.UI.TaskDialog.Show("Thông báo", "Vui lòng mở một mô hình Revit trước khi chạy lệnh.");
                return Result.Failed;
            }

            Document doc = uidoc.Document;
            ICollection<ElementId> ids = uidoc.Selection.GetElementIds();

            if (ids == null || ids.Count == 0)
            {
                Autodesk.Revit.UI.TaskDialog.Show("Thông báo", "Hãy chọn ít nhất một bức tường (Wall) trước khi chạy lệnh.");
                return Result.Succeeded;
            }

            foreach (ElementId elemId in ids)
            {
                Element? elem = doc.GetElement(elemId);
                if (elem is Wall wall)
                {
                    GetFacesAndEdges(wall);
                }
            }

            return Result.Succeeded;
        }

        private static void GetFacesAndEdges(Wall wall)
        {
            // Thiết lập các thông số mức độ thông tin hình học, dùng giá trị mặc định
            Options opt = new Options();

            // Lấy đối tượng hình học của tường (Solid, Face, Edge/Line...)
            GeometryElement? geomElem = wall.get_Geometry(opt);
            if (geomElem == null)
            {
                return;
            }

            foreach (GeometryObject geomObj in geomElem)
            {
                if (geomObj is Solid geomSolid && geomSolid.Faces.Size > 0)
                {
                    int faces = 0;
                    int edges = 0;

                    foreach (Face geomFace in geomSolid.Faces)
                    {
                        faces++;
                    }

                    foreach (Edge geomEdge in geomSolid.Edges)
                    {
                        edges++;
                    }

                    StringBuilder sb = new StringBuilder();
                    sb.Append("Bức tường này gồm có ")
                      .Append(edges)
                      .Append(" cạnh và ")
                      .Append(faces)
                      .Append(" mặt");

                    MessageBox.Show(sb.ToString());
                }
            }
        }
    }
}
