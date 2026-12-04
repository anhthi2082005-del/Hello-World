using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using Autodesk.Revit.UI.Selection;
using System;
using System.Collections.Generic;
using System.Linq;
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

            try
            {
                XYZ point1 = uidoc.Selection.PickPoint("Chọn điểm thứ 1");
                XYZ point2 = uidoc.Selection.PickPoint("Chọn điểm thứ 2");
                XYZ point3 = uidoc.Selection.PickPoint("Chọn điểm thứ 3");
                XYZ point4 = uidoc.Selection.PickPoint("Chọn điểm thứ 4");

                // Đưa 4 điểm về cùng cao độ Z của điểm 1 để đảm bảo đồng phẳng
                double z = point1.Z;
                point2 = new XYZ(point2.X, point2.Y, z);
                point3 = new XYZ(point3.X, point3.Y, z);
                point4 = new XYZ(point4.X, point4.Y, z);

                Line line1 = Line.CreateBound(point1, point2);
                Line line2 = Line.CreateBound(point2, point3);
                Line line3 = Line.CreateBound(point3, point4);
                Line line4 = Line.CreateBound(point4, point1);

                CurveLoop curveArray = new CurveLoop();
                curveArray.Append(line1);
                curveArray.Append(line2);
                curveArray.Append(line3);
                curveArray.Append(line4);

                List<CurveLoop> profiles = new List<CurveLoop>
                {
                    curveArray
                };

                // Tìm Level "Level 2", nếu không có thì lấy Level của mặt bằng đang mở hoặc Level đầu tiên
                Level? level = new FilteredElementCollector(doc)
                    .OfClass(typeof(Level))
                    .Cast<Level>()
                    .FirstOrDefault(e => e.Name.Equals("Level 2"))
                    ?? doc.ActiveView.GenLevel
                    ?? new FilteredElementCollector(doc).OfClass(typeof(Level)).Cast<Level>().FirstOrDefault();

                if (level == null)
                {
                    MessageBox.Show("Không tìm thấy Level nào trong dự án!");
                    return Result.Failed;
                }

                FloorType? floorType = new FilteredElementCollector(doc)
                    .OfClass(typeof(FloorType))
                    .Cast<FloorType>()
                    .FirstOrDefault(e => !e.IsFoundationSlab)
                    ?? new FilteredElementCollector(doc).OfClass(typeof(FloorType)).Cast<FloorType>().FirstOrDefault();

                if (floorType == null)
                {
                    MessageBox.Show("Không tìm thấy FloorType nào trong dự án!");
                    return Result.Failed;
                }

                using (Transaction tx = new Transaction(doc, "Create Sloped Slab"))
                {
                    tx.Start();
                    Floor floor = Floor.Create(
                        doc,
                        profiles,
                        floorType.Id,
                        level.Id,
                        true,
                        line2,
                        0.0
                    );
                    tx.Commit();
                }

                return Result.Succeeded;
            }
            catch (Autodesk.Revit.Exceptions.OperationCanceledException)
            {
                return Result.Cancelled;
            }
            catch (Exception ex)
            {
                message = ex.Message;
                return Result.Failed;
            }
        }
    }
}
