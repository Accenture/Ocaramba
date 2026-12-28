// <copyright file="DataDrivenHelper.cs" company="Accenture">
// Copyright (c) Objectivity Bespoke Software Specialists. All rights reserved.
// </copyright>
// <license>
//     The MIT License (MIT)
//     Permission is hereby granted, free of charge, to any person obtaining a copy
//     of this software and associated documentation files (the "Software"), to deal
//     in the Software without restriction, including without limitation the rights
//     to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
//     copies of the Software, and to permit persons to whom the Software is
//     furnished to do so, subject to the following conditions:
//     The above copyright notice and this permission notice shall be included in all
//     copies or substantial portions of the Software.
//     THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
//     IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
//     FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
//     AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
//     LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
//     OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
//     SOFTWARE.
// </license>

namespace Ocaramba.Tests.NUnit.DataDriven
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.IO;
    using System.Linq;
    using System.Runtime.InteropServices;
    using System.Text.RegularExpressions;
    using System.Xml.Linq;
    using global::NUnit.Framework;
    using NLog;
    using ClosedXML.Excel;
    using Ocaramba.Exceptions;

    /// <summary>
    /// XML DataDriven methods for NUnit test framework <see href="https://github.com/ObjectivityLtd/Ocaramba/wiki/DataDriven-tests-from-Xml-files">More details on wiki</see>
    /// </summary>
    public static class DataDrivenHelper
    {
        private static readonly NLog.Logger Logger = LogManager.GetCurrentClassLogger();


        /// <summary>
        /// Reads the data drive file and set test name.
        /// </summary>
        /// <param name="folder">Full path to XML DataDriveFile file</param>
        /// <param name="testData">Name of the child element in xml file.</param>
        /// <param name="diffParam">Values of listed parameters will be used in test case name.</param>
        /// <param name="testName">Name of the test, use as prefix for test case name.</param>
        /// <returns>
        /// IEnumerable TestCaseData
        /// </returns>
        /// <exception cref="System.ArgumentNullException">Exception when element not found in file</exception>
        /// <exception cref="DataDrivenReadException">Exception when parameter not found in row</exception>
        /// <example>How to use it: <code>
        /// public static IEnumerable Credentials
        /// {
        /// get { return DataDrivenHelper.ReadDataDriveFile(ProjectBaseConfiguration.DataDrivenFile, "credential", new[] { "user", "password" }, "credential"); }
        /// }
        /// </code></example>
        public static IEnumerable<TestCaseData> ReadDataDriveFile(string folder, string testData, string[] diffParam, [Optional] string testName)
        {
            var doc = XDocument.Load(folder);

            if (!doc.Descendants(testData).Any())
            {
                throw new ArgumentNullException(string.Format(" Exception while reading Data Driven file\n row '{0}' not found \n in file '{1}'", testData, folder));
            }

            foreach (XElement element in doc.Descendants(testData))
            {
                var testParams = element.Attributes().ToDictionary(k => k.Name.ToString(), v => v.Value);

                var testCaseName = string.IsNullOrEmpty(testName) ? testData : testName;
                try
                {
                    testCaseName = TestCaseName(diffParam, testParams, testCaseName);
                }
                catch (DataDrivenReadException e)
                {
                    throw new DataDrivenReadException(
                        string.Format(
                            " Exception while reading Data Driven file\n test data '{0}' \n test name '{1}' \n searched key '{2}' not found in row \n '{3}'  \n in file '{4}'",
                            testData,
                            testName,
                            e.Message,
                            element,
                            folder));
                }

                var data = new TestCaseData(testParams);
                data.SetName(testCaseName);
                yield return data;
            }
        }

        /// <summary>
        /// Reads the Csv data drive file and set test name.
        /// </summary>
        /// <param name="file">Full path to csv DataDriveFile file</param>
        /// <param name="diffParam">The difference parameter.</param>
        /// <param name="testName">Name of the test, use as prefix for test case name.</param>
        /// <returns>
        /// IEnumerable TestCaseData
        /// </returns>
        /// <exception cref="System.InvalidOperationException">Exception when wrong cell type in file</exception>
        /// <exception cref="DataDrivenReadException">Exception when parameter not found in row</exception>
        /// <example>How to use it: <code>
        ///  {
        ///  var path = Directory.GetCurrentDirectory();
        ///  path = string.Format(CultureInfo.CurrentCulture, "{0}{1}", path, @"\DataDriven\TestDataCsv.csv");
        ///  return DataDrivenHelper.ReadDataDriveFileCsv(path, new[] { "user", "password" }, "credentialCsv");
        ///  }
        /// </code></example>
        public static IEnumerable<TestCaseData> ReadDataDriveFileCsv(string file, string[] diffParam, string testName)
        {
            using (var fs = File.OpenRead(file))
            using (var sr = new StreamReader(fs))
            {
                string line = string.Empty;
                line = sr.ReadLine();
                string[] columns = line.Split(
                                new char[] { ';' },
                                StringSplitOptions.None);

                var columnsNumber = columns.Length;
                var row = 1;

                while (line != null)
                {
                    string testCaseName;
                    line = sr.ReadLine();
                    if (line != null)
                    {
                        var testParams = new Dictionary<string, string>();

                        string[] split = line.Split(
                            new char[] { ';' },
                            StringSplitOptions.None);

                        for (int i = 0; i < columnsNumber; i++)
                        {
                            testParams.Add(columns[i], split[i]);
                        }

                        try
                        {
                            testCaseName = TestCaseName(diffParam, testParams, testName);
                        }
                        catch (DataDrivenReadException e)
                        {
                            throw new DataDrivenReadException(
                            string.Format(
                                       " Exception while reading Csv Data Driven file\n searched key '{0}' not found \n for test {1} in file '{2}' at row {3}",
                                        e.Message,
                                        testName,
                                        file,
                                        row));
                        }

                        row = row + 1;

                        var data = new TestCaseData(testParams);
                        data.SetName(testCaseName);
                        yield return data;
                    }
                }
            }
        }

        /// <summary>
        /// Reads the data drive file without setting test name.
        /// </summary>
        /// <param name="folder">Full path to XML DataDriveFile file</param>
        /// <param name="testData">Name of the child element in xml file.</param>
        /// <returns>
        /// IEnumerable TestCaseData
        /// </returns>
        /// <exception cref="System.ArgumentNullException">Exception when element not found in file</exception>
        /// <example>How to use it: <code>
        /// public static IEnumerable Credentials
        /// {
        /// get { return DataDrivenHelper.ReadDataDriveFile(ProjectBaseConfiguration.DataDrivenFile, "credential"); }
        /// }
        /// </code></example>
        public static IEnumerable<TestCaseData> ReadDataDriveFile(string folder, string testData)
        {
            var doc = XDocument.Load(folder);
            if (!doc.Descendants(testData).Any())
            {
                throw new ArgumentNullException(string.Format(CultureInfo.CurrentCulture, "Exception while reading Data Driven file\n row '{0}' not found \n in file '{1}'", testData, folder));
            }

            return doc.Descendants(testData).Select(element => element.Attributes().ToDictionary(k => k.Name.ToString(), v => v.Value)).Select(testParams => new TestCaseData(testParams));
        }

        /// <summary>
        /// Reads the Excel data drive file and optionally set test name.
        /// </summary>
        /// <param name="path">Full path to Excel DataDriveFile file</param>
        /// <param name="sheetName">Name of the sheet at xlsx file.</param>
        /// <param name="diffParam">Optional values of listed parameters will be used in test case name.</param>
        /// <param name="testName">Optional name of the test, use as prefix for test case name.</param>
        /// <returns>
        /// IEnumerable TestCaseData
        /// </returns>
        /// <exception cref="System.InvalidOperationException">Exception when wrong cell type in file</exception>
        /// <exception cref="DataDrivenReadException">Exception when parameter not found in row</exception>
        /// <example>How to use it: <code>
        /// public static IEnumerable CredentialsFromExcel
        /// {
        /// get { return DataDrivenHelper.ReadXlsxDataDriveFile(ProjectBaseConfiguration.DataDrivenFileXlsx, "credential", new[] { "user", "password" }, "credentialExcel"); }
        /// }
        /// </code></example>
        public static IEnumerable<TestCaseData> ReadXlsxDataDriveFile(string path, string sheetName, [Optional] string[] diffParam, [Optional] string testName)
        {
            Logger.Debug("Sheet {0} in file: {1}", sheetName, path);
            using (var wb = new XLWorkbook(path))
            {
                var sh = wb.Worksheet(sheetName);
                int totalRows = sh.LastRowUsed().RowNumber();
                int totalCols = sh.Row(1).LastCellUsed().Address.ColumnNumber;

                var row = 1;
                for (int i = 2; i <= totalRows; i++, row++)
                {
                    var column = 0;
                    var testParams = new Dictionary<string, string>();
                    for (int j = 1; j <= totalCols; j++, column++)
                    {
                        var headerCell = sh.Row(1).Cell(j);
                        if (headerCell.HasFormula || headerCell.DataType != XLDataType.Text)
                        {
                            throw new InvalidOperationException(string.Format("Cell with name of parameter must be string only, file {0} at sheet {1} row {2} column {3}", path, sheetName, 0, column));
                        }

                        var cell = sh.Row(i).Cell(j);
                        if (cell.HasFormula)
                        {
                            throw new InvalidOperationException(string.Format("Not supported cell type Formula in file {0} at sheet {1} row {2} column {3}", path, sheetName, row, column));
                        }

                        switch (cell.DataType)
                        {
                            case XLDataType.Text:
                                testParams.Add(headerCell.GetString(), cell.GetString());
                                break;
                            case XLDataType.Number:
                                testParams.Add(headerCell.GetString(), cell.GetDouble().ToString(CultureInfo.CurrentCulture));
                                break;
                            case XLDataType.DateTime:
                                testParams.Add(headerCell.GetString(), cell.GetDateTime().ToOADate().ToString(CultureInfo.CurrentCulture));
                                break;
                            default:
                                throw new InvalidOperationException(string.Format("Not supported cell type {0} in file {1} at sheet {2} row {3} column {4}", cell.DataType, path, sheetName, row, column));
                        }
                    }

                    // set test name
                    var testCaseName = string.IsNullOrEmpty(testName) ? sheetName : testName;

                    if (diffParam != null && diffParam.Any())
                    {
                        try
                        {
                            testCaseName = TestCaseName(diffParam, testParams, testCaseName);
                        }
                        catch (DataDrivenReadException e)
                        {
                            throw new DataDrivenReadException(
                                string.Format(
                                    " Exception while reading Excel Data Driven file\n searched key '{0}' not found at sheet '{1}' \n for test {2} in file '{3}' at row {4}",
                                    e.Message,
                                    sheetName,
                                    testName,
                                    path,
                                    row));
                        }
                    }
                    else
                    {
                        testCaseName = testCaseName + "_row(" + row + ")";
                    }

                    var data = new TestCaseData(testParams);
                    data.SetName(testCaseName);
                    yield return data;
                }
            }
        }

        /// <summary>
        /// Get the name of test case from value of parameters.
        /// </summary>
        /// <param name="diffParam">The difference parameter.</param>
        /// <param name="testParams">The test parameters.</param>
        /// <param name="testCaseName">Name of the test case.</param>
        /// <returns>Test case name</returns>
        /// <exception cref="NullReferenceException">Exception when trying to set test case name</exception>
        private static string TestCaseName(string[] diffParam, Dictionary<string, string> testParams, string testCaseName)
        {
            if (diffParam != null && diffParam.Any())
            {
                foreach (var p in diffParam)
                {
                    string keyValue;
                    bool keyFlag = testParams.TryGetValue(p, out keyValue);

                    if (keyFlag)
                    {
                        if (!string.IsNullOrEmpty(keyValue))
                        {
                            testCaseName += "_" + Regex.Replace(keyValue, "[^0-9a-zA-Z]+", "_");
                        }
                    }
                    else
                    {
                        throw new DataDrivenReadException(p);
                    }
                }
            }

            return testCaseName;
        }
    }
}
