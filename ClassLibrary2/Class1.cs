using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Windows.Forms;

namespace ClassLibrary2
{
    [Autodesk.Revit.Attributes.Transaction(Autodesk.Revit.Attributes.TransactionMode.Manual)]
    public class Class1 : IExternalCommand
    {
        private readonly string[] _wallParamNames =
        [
            "ElementID",
            "Position_X1",
            "Position_Y1",
            "Position_Z1",
            "Position_X2",
            "Position_Y2",
            "Position_Z2"
        ];

        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            UIApplication uiApp = commandData.Application;
            UIDocument? uiDoc = uiApp.ActiveUIDocument;

            if (uiDoc == null || uiDoc.Document == null)
            {
                Autodesk.Revit.UI.TaskDialog.Show("Thông báo", "Vui lòng mở một mô hình Revit trước khi chạy lệnh.");
                return Result.Failed;
            }

            Document doc = uiDoc.Document;

            if (doc.IsFamilyDocument)
            {
                Autodesk.Revit.UI.TaskDialog.Show("Thông báo", "Lệnh này chỉ chạy trên file dự án (.rvt), không chạy trên file Family (.rfa).");
                return Result.Failed;
            }

            try
            {
                // 1. Khởi tạo file Shared Parameter ở thư mục Documents để tránh lỗi quyền ghi vào ổ C:\
                string sharedParamPath = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                    "RevitAPI_Temp",
                    "WallSharedParameter.txt");

                string? folder = Path.GetDirectoryName(sharedParamPath);
                if (!string.IsNullOrEmpty(folder) && !Directory.Exists(folder))
                {
                    Directory.CreateDirectory(folder);
                }

                if (!File.Exists(sharedParamPath))
                {
                    using (File.Create(sharedParamPath)) { }
                }

                uiApp.Application.SharedParametersFilename = sharedParamPath;
                DefinitionFile? defFile = uiApp.Application.OpenSharedParameterFile();

                if (defFile == null)
                {
                    Autodesk.Revit.UI.TaskDialog.Show("Lỗi", "Không thể mở file Shared Parameter.");
                    return Result.Failed;
                }

                // 2. Tạo 7 Shared Parameter kiểu Text và gắn Instance Binding cho Category Tường (OST_Walls)
                using (Transaction transBind = new Transaction(doc, "Add Wall Position Parameters"))
                {
                    transBind.Start();

                    DefinitionGroup group = defFile.Groups.get_Item("Revit API Wall")
                                            ?? defFile.Groups.Create("Revit API Wall");

                    Category? wallCategory = Category.GetCategory(doc, BuiltInCategory.OST_Walls);
                    if (wallCategory == null)
                    {
                        transBind.RollBack();
                        Autodesk.Revit.UI.TaskDialog.Show("Lỗi", "Không tìm thấy Category Tường (OST_Walls) trong dự án.");
                        return Result.Failed;
                    }

                    CategorySet wallCategories = uiApp.Application.Create.NewCategorySet();
                    wallCategories.Insert(wallCategory);

                    InstanceBinding instanceBinding = uiApp.Application.Create.NewInstanceBinding(wallCategories);
                    BindingMap bindingMap = doc.ParameterBindings;

                    foreach (string paramName in _wallParamNames)
                    {
                        EnsureWallParameterBound(uiApp, bindingMap, group, instanceBinding, wallCategory, paramName);
                    }

                    transBind.Commit();
                }

                // 3. Lấy danh sách Tường (ưu tiên các tường đang chọn; nếu không chọn thì lấy tất cả tường trong dự án)
                List<Wall> walls = GetTargetWalls(uiDoc, doc);

                if (walls.Count == 0)
                {
                    Autodesk.Revit.UI.TaskDialog.Show("Thông báo", "Không tìm thấy đối tượng Tường (Wall) nào trong mô hình.");
                    return Result.Succeeded;
                }

                // 4. Ghi ElementID và tọa độ điểm đầu (X1, Y1, Z1), điểm cuối (X2, Y2, Z2) của từng Tường
                int count = 0;
                using (Transaction transWrite = new Transaction(doc, "Write Wall Position Data"))
                {
                    transWrite.Start();

                    foreach (Wall wall in walls)
                    {
                        if (wall.Location is not LocationCurve locCurve || locCurve.Curve == null || !locCurve.Curve.IsBound)
                        {
                            continue;
                        }

                        XYZ p1 = locCurve.Curve.GetEndPoint(0);
                        XYZ p2 = locCurve.Curve.GetEndPoint(1);

                        SetTextParameter(wall, "ElementID", wall.Id.Value.ToString(CultureInfo.InvariantCulture));
                        SetTextParameter(wall, "Position_X1", p1.X.ToString("G17", CultureInfo.InvariantCulture));
                        SetTextParameter(wall, "Position_Y1", p1.Y.ToString("G17", CultureInfo.InvariantCulture));
                        SetTextParameter(wall, "Position_Z1", p1.Z.ToString("G17", CultureInfo.InvariantCulture));
                        SetTextParameter(wall, "Position_X2", p2.X.ToString("G17", CultureInfo.InvariantCulture));
                        SetTextParameter(wall, "Position_Y2", p2.Y.ToString("G17", CultureInfo.InvariantCulture));
                        SetTextParameter(wall, "Position_Z2", p2.Z.ToString("G17", CultureInfo.InvariantCulture));

                        count++;
                    }

                    transWrite.Commit();
                }

                MessageBox.Show(
                    $"Đã tạo trường dữ liệu Text và ghi tọa độ thành công cho {count} đối tượng Tường!",
                    "Thành công",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);

                return Result.Succeeded;
            }
            catch (Exception ex)
            {
                message = ex.Message;
                MessageBox.Show($"Lỗi: {ex.Message}", "Lỗi thực thi", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return Result.Failed;
            }
        }

        private static void EnsureWallParameterBound(
            UIApplication uiApp,
            BindingMap bindingMap,
            DefinitionGroup group,
            InstanceBinding wallInstanceBinding,
            Category wallCategory,
            string parameterName)
        {
            DefinitionBindingMapIterator it = bindingMap.ForwardIterator();
            it.Reset();
            while (it.MoveNext())
            {
                if (it.Key != null && it.Key.Name.Equals(parameterName, StringComparison.OrdinalIgnoreCase))
                {
                    if (it.Current is ElementBinding existingBinding)
                    {
                        if (!existingBinding.Categories.Contains(wallCategory))
                        {
                            CategorySet updatedCategories = uiApp.Application.Create.NewCategorySet();
                            foreach (Category cat in existingBinding.Categories)
                            {
                                updatedCategories.Insert(cat);
                            }
                            updatedCategories.Insert(wallCategory);

                            ElementBinding newBinding = existingBinding is InstanceBinding
                                ? uiApp.Application.Create.NewInstanceBinding(updatedCategories)
                                : uiApp.Application.Create.NewTypeBinding(updatedCategories);

                            bindingMap.ReInsert(it.Key, newBinding, GroupTypeId.Text);
                        }
                    }
                    return;
                }
            }

            Definition? def = group.Definitions.get_Item(parameterName);
            if (def == null)
            {
                ExternalDefinitionCreationOptions options =
                    new ExternalDefinitionCreationOptions(parameterName, SpecTypeId.String.Text);
                def = group.Definitions.Create(options);
            }

            bindingMap.Insert(def, wallInstanceBinding, GroupTypeId.Text);
        }

        private static List<Wall> GetTargetWalls(UIDocument uiDoc, Document doc)
        {
            List<Wall> walls = [];
            ICollection<ElementId> selectedIds = uiDoc.Selection.GetElementIds();

            if (selectedIds != null && selectedIds.Count > 0)
            {
                foreach (ElementId id in selectedIds)
                {
                    if (doc.GetElement(id) is Wall wall)
                    {
                        walls.Add(wall);
                    }
                }
            }
            else
            {
                FilteredElementCollector collector = new FilteredElementCollector(doc);
                IList<Element> elements = collector
                    .OfCategory(BuiltInCategory.OST_Walls)
                    .WhereElementIsNotElementType()
                    .ToElements();

                foreach (Element el in elements)
                {
                    if (el is Wall wall)
                    {
                        walls.Add(wall);
                    }
                }
            }

            return walls;
        }

        private static void SetTextParameter(Element element, string parameterName, string value)
        {
            Parameter? param = element.LookupParameter(parameterName);
            if (param != null && !param.IsReadOnly && param.StorageType == StorageType.String)
            {
                param.Set(value);
            }
        }
    }
}
