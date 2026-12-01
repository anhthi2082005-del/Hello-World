using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using System;
using System.Collections.Generic;
using System.IO;
using System.Windows.Forms;

namespace BT_1_12
{
    [Transaction(TransactionMode.Manual)]
    public class Class1 : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            UIDocument uidoc = commandData.Application.ActiveUIDocument;
            if (uidoc == null)
            {
                MessageBox.Show("Vui lòng mở một dự án Revit trước khi chạy lệnh!");
                return Result.Cancelled;
            }

            ICollection<ElementId> ids = uidoc.Selection.GetElementIds();
            if (ids.Count == 0)
            {
                MessageBox.Show("Vui lòng chọn ít nhất một đối tượng tường trước khi chạy lệnh!");
                return Result.Cancelled;
            }

            Document doc = uidoc.Document;
            string modelPath = doc.PathName;
            if (string.IsNullOrEmpty(modelPath))
            {
                MessageBox.Show("Vui lòng lưu file dự án (.rvt) trước khi xuất kết quả!");
                return Result.Cancelled;
            }

            string? folderPath = Path.GetDirectoryName(modelPath);
            string outputPath = Path.Combine(folderPath ?? Environment.GetFolderPath(Environment.SpecialFolder.Desktop), "Result.txt");

            using (StreamWriter sw = new StreamWriter(outputPath))
            {
                sw.WriteLine("BaseConstraint\tVolume\tArea\tLength");
                foreach (ElementId elemId in ids)
                {
                    Element elem = doc.GetElement(elemId);
                    Wall? wall = elem as Wall;
                    if (wall != null)
                    {
                        string condition = findCondition(wall, doc);
                        double volume = findVolume(wall);
                        double area = findArea(wall);
                        double length = findLength(wall);
                        sw.WriteLine($"{condition}\t{volume}\t{area}\t{length}");
                    }
                }
            }

            MessageBox.Show("Đã lưu file dữ liệu của tường thành công:\n" + outputPath);
            return Result.Succeeded;
        }

        private double findVolume(Element elem)
        {
            Parameter? param = elem.get_Parameter(BuiltInParameter.HOST_VOLUME_COMPUTED) ?? elem.LookupParameter("Volume");
            return param?.AsDouble() ?? 0.0;
        }

        private string findCondition(Element elem, Document doc)
        {
            Parameter? param = elem.get_Parameter(BuiltInParameter.WALL_BASE_CONSTRAINT) ?? elem.LookupParameter("Base Constraint");
            if (param != null)
            {
                ElementId levelId = param.AsElementId();
                if (levelId != ElementId.InvalidElementId)
                {
                    Element? level = doc.GetElement(levelId);
                    if (level != null)
                    {
                        return level.Name;
                    }
                }
            }
            return "N/A";
        }

        private double findArea(Element elem)
        {
            Parameter? param = elem.get_Parameter(BuiltInParameter.HOST_AREA_COMPUTED) ?? elem.LookupParameter("Area");
            return param?.AsDouble() ?? 0.0;
        }

        private double findLength(Element elem)
        {
            Parameter? param = elem.get_Parameter(BuiltInParameter.CURVE_ELEM_LENGTH) ?? elem.LookupParameter("Length");
            return param?.AsDouble() ?? 0.0;
        }
    }
}
