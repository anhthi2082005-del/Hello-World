using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace BT_1_12
{
    [Transaction(TransactionMode.Manual)]
    public class Class1 : IExternalCommand
    {
        public Result Execute(
            ExternalCommandData commandData,
            ref string message,
            ElementSet elements)
        {
            UIDocument? uidoc = commandData.Application.ActiveUIDocument;
            if (uidoc == null)
            {
                message = "Vui long mo mot mo hinh Revit truoc khi chay lenh.";
                return Result.Failed;
            }

            Document doc = uidoc.Document;

            try
            {
                // PHAN 1: LOC TOAN BO TUONG
                FilteredElementCollector collector = new FilteredElementCollector(doc);

                ElementCategoryFilter filter = new ElementCategoryFilter(BuiltInCategory.OST_Walls);

                IList<Element> wallList = collector
                    .WherePasses(filter)
                    .WhereElementIsNotElementType()
                    .ToElements();

                StringBuilder output = new StringBuilder();
                output.AppendLine($"Tat ca cac tuong trong mo hinh BIM: {wallList.Count}");
                output.AppendLine();

                foreach (Element element in wallList)
                {
                    if (element is Wall wall)
                    {
                        double widthMm = ChangeUnitFeetToMillimeter(wall.WallType.Width);

                        output.AppendLine($"ID: {wall.Id}");
                        output.AppendLine($"Width = {widthMm} mm");
                        output.AppendLine();
                    }
                }

                MessageBox.Show(output.ToString());

                // PHAN 2: TAO SHARED PARAMETER NOTE
                string filePath = @"D:\ShareParameter.txt";

                string? shareDir = Path.GetDirectoryName(filePath);
                if (string.IsNullOrEmpty(shareDir) || !Directory.Exists(shareDir))
                {
                    message = "Khong tim thay thu muc chua file Shared Parameter: " + filePath;
                    return Result.Failed;
                }

                if (!File.Exists(filePath))
                {
                    File.Create(filePath).Close();
                }

                doc.Application.SharedParametersFilename = filePath;

                DefinitionFile? defFile = doc.Application.OpenSharedParameterFile();
                if (defFile == null)
                {
                    message = "Khong mo duoc file Shared Parameter.";
                    return Result.Failed;
                }

                bool bindResult;

                using (Transaction trans = new Transaction(doc))
                {
                    trans.Start("instance binding");

                    bindResult = SetNewParameterToTypeWall(uidoc.Application, defFile);
                    if (bindResult)
                    {
                        trans.Commit();
                    }
                    else
                    {
                        trans.RollBack();
                    }
                }

                if (bindResult)
                {
                    MessageBox.Show("Successfully add the new parameter \"Note\" by instance binding!");
                }
                else
                {
                    MessageBox.Show(
                        "Khong them moi duoc parameter Note. " +
                        "Co the parameter da ton tai.");
                }

                // PHAN 3: XUAT DU LIEU COT DUOC CHON
                ICollection<ElementId> ids = uidoc.Selection.GetElementIds();

                string modelPath = doc.PathName;
                if (string.IsNullOrEmpty(modelPath))
                {
                    message = "Hay luu mo hinh Revit truoc khi xuat file.";
                    return Result.Failed;
                }

                string? modelDir = Path.GetDirectoryName(modelPath);
                string resultPath = Path.Combine(
                    modelDir ?? Environment.GetFolderPath(Environment.SpecialFolder.Desktop),
                    "Result.txt");

                int columnCount = 0;

                using (StreamWriter sw = new StreamWriter(resultPath, false, Encoding.UTF8))
                {
                    sw.WriteLine("BaseConstraint\tVolume\tB\tH");

                    foreach (ElementId elemId in ids)
                    {
                        Element? elem = doc.GetElement(elemId);

                        if (elem is FamilyInstance column &&
                            column.Category != null &&
                            column.Category.Id.Value == (long)BuiltInCategory.OST_StructuralColumns)
                        {
                            FamilySymbol type = column.Symbol;

                            Parameter? bParam = type.LookupParameter("b") ?? type.LookupParameter("B");
                            Parameter? hParam = type.LookupParameter("h") ?? type.LookupParameter("H");

                            if (bParam == null || hParam == null)
                                continue;

                            string condition = findCondition(column, doc);
                            double volume = findVolume(column);
                            double b = ChangeUnitFeetToMillimeter(bParam.AsDouble());
                            double h = ChangeUnitFeetToMillimeter(hParam.AsDouble());

                            sw.WriteLine(
                                condition + "\t" +
                                volume.ToString(CultureInfo.InvariantCulture) + "\t" +
                                b.ToString(CultureInfo.InvariantCulture) + "\t" +
                                h.ToString(CultureInfo.InvariantCulture));

                            columnCount++;
                        }
                    }
                }

                MessageBox.Show(
                    "Da luu file du lieu cua cot thanh cong!" +
                    "\nSo cot da xuat: " + columnCount);

                // PHAN 4: TU DONG MO BANG NOTEPAD
                Process.Start(new ProcessStartInfo
                {
                    FileName = "notepad.exe",
                    Arguments = "\"" + resultPath + "\"",
                    UseShellExecute = true
                });

                return Result.Succeeded;
            }
            catch (Exception ex)
            {
                message = ex.Message;
                return Result.Failed;
            }
        }

        // DOI DON VI FEET SANG MILLIMETER
        private static double ChangeUnitFeetToMillimeter(double value)
        {
            return Math.Round(
                UnitUtils.ConvertFromInternalUnits(
                    value, UnitTypeId.Millimeters), 2);
        }

        // HAM TAO SHARED PARAMETER NOTE CHO WALL
        private bool SetNewParameterToTypeWall(
            UIApplication uiapp,
            DefinitionFile defFile)
        {
            DefinitionGroup? group = defFile.Groups.get_Item("MyParameters");
            if (group == null)
            {
                group = defFile.Groups.Create("MyParameters");
            }

            Definition? definition = group.Definitions.get_Item("Note");
            if (definition == null)
            {
                ExternalDefinitionCreationOptions option =
                    new ExternalDefinitionCreationOptions("Note", SpecTypeId.String.Text);

                definition = group.Definitions.Create(option);
            }

            CategorySet categories = uiapp.Application.Create.NewCategorySet();

            Category? wallCategory = Category.GetCategory(
                uiapp.ActiveUIDocument.Document,
                BuiltInCategory.OST_Walls);

            if (wallCategory == null)
                return false;

            categories.Insert(wallCategory);

            InstanceBinding instanceBinding =
                uiapp.Application.Create.NewInstanceBinding(categories);

            BindingMap bindingMap =
                uiapp.ActiveUIDocument.Document.ParameterBindings;

            bool bindResult = bindingMap.Insert(
                definition,
                instanceBinding,
                GroupTypeId.Text);

            return bindResult;
        }

        // LAY THE TICH COT
        private double findVolume(Element elem)
        {
            Parameter? para = elem.get_Parameter(BuiltInParameter.HOST_VOLUME_COMPUTED);
            return para != null ? para.AsDouble() : 0.0;
        }

        // LAY BASE CONSTRAINT CUA COT
        private string findCondition(Element elem, Document doc)
        {
            Parameter? para = elem.get_Parameter(BuiltInParameter.FAMILY_BASE_LEVEL_PARAM);
            if (para == null)
                return "";

            ElementId levelId = para.AsElementId();
            if (levelId == ElementId.InvalidElementId)
                return "";

            Element? level = doc.GetElement(levelId);
            return level != null ? level.Name : "";
        }
    }
}
