#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Xml;
using UnityEngine;

namespace Features.MonologSystem
{
    public static class OdsParser
    {
        public static List<string[]> ParseSheet(string odsPath, string sheetName, int skipRows = 1)
        {
            if (!File.Exists(odsPath))
            {
                Debug.LogError($"[OdsParser] File not found: {odsPath}");
                return null;
            }

            var rows = new List<string[]>();

            using var fileStream = new FileStream(odsPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            using var memoryStream = new MemoryStream();
            fileStream.CopyTo(memoryStream);
            memoryStream.Position = 0;
            using var zip = new ZipArchive(memoryStream, ZipArchiveMode.Read);
            var contentEntry = zip.GetEntry("content.xml");
            if (contentEntry == null)
            {
                Debug.LogError("[OdsParser] content.xml not found in .ods archive.");
                return null;
            }

            using var stream = contentEntry.Open();
            var doc = new XmlDocument();
            doc.Load(stream);

            var nsManager = new XmlNamespaceManager(doc.NameTable);
            nsManager.AddNamespace("office", "urn:oasis:names:tc:opendocument:xmlns:office:1.0");
            nsManager.AddNamespace("table", "urn:oasis:names:tc:opendocument:xmlns:table:1.0");
            nsManager.AddNamespace("text", "urn:oasis:names:tc:opendocument:xmlns:text:1.0");

            var tables = doc.SelectNodes("//table:table", nsManager);
            if (tables == null)
            {
                Debug.LogError("[OdsParser] No tables found in .ods file.");
                return null;
            }

            XmlNode targetTable = null;
            foreach (XmlNode table in tables)
            {
                var name = table.Attributes?["table:name"]?.Value;
                if (string.Equals(name, sheetName, StringComparison.OrdinalIgnoreCase))
                {
                    targetTable = table;
                    break;
                }
            }

            if (targetTable == null)
            {
                Debug.LogError($"[OdsParser] Sheet '{sheetName}' not found. Available sheets:");
                foreach (XmlNode table in tables)
                    Debug.LogError($"  - {table.Attributes?["table:name"]?.Value}");
                return null;
            }

            var rowNodes = targetTable.SelectNodes("table:table-row", nsManager);
            if (rowNodes == null)
                return rows;

            int rowIndex = 0;
            foreach (XmlNode rowNode in rowNodes)
            {
                int rowRepeat = GetRepeatCount(rowNode, "table:number-rows-repeated");
                for (int r = 0; r < rowRepeat; r++)
                {
                    if (rowIndex >= skipRows)
                    {
                        var cells = ParseRow(rowNode, nsManager);
                        if (cells != null && cells.Length > 0 && !string.IsNullOrWhiteSpace(cells[0]))
                            rows.Add(cells);
                    }
                    rowIndex++;
                }
            }

            return rows;
        }

        private static string[] ParseRow(XmlNode rowNode, XmlNamespaceManager nsManager)
        {
            var cellNodes = rowNode.SelectNodes("table:table-cell", nsManager);
            if (cellNodes == null)
                return Array.Empty<string>();

            var cells = new List<string>();
            foreach (XmlNode cellNode in cellNodes)
            {
                int colRepeat = GetRepeatCount(cellNode, "table:number-columns-repeated");
                string value = GetCellText(cellNode, nsManager);
                for (int i = 0; i < colRepeat; i++)
                    cells.Add(value);
            }

            return cells.ToArray();
        }

        private static string GetCellText(XmlNode cellNode, XmlNamespaceManager nsManager)
        {
            var textNodes = cellNode.SelectNodes("text:p", nsManager);
            if (textNodes == null || textNodes.Count == 0)
                return string.Empty;

            var parts = new List<string>();
            foreach (XmlNode textNode in textNodes)
                parts.Add(textNode.InnerText);

            return string.Join("\n", parts);
        }

        private static int GetRepeatCount(XmlNode node, string attributeName)
        {
            var attr = node.Attributes?[attributeName];
            if (attr != null && int.TryParse(attr.Value, out int count))
                return Math.Min(count, 1000);
            return 1;
        }
    }
}
#endif
