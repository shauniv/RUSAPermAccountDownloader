using Microsoft.VisualBasic.FileIO;
using OpenQA.Selenium;
using OpenQA.Selenium.Chrome;
using OpenQA.Selenium.Interactions;
using OpenQA.Selenium.Support.UI;
using Syroot.Windows.IO;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Security.Policy;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace RUSAPermAccountDownloader
{
    internal class Program
    {
        private class PermAccountDownloader
        {
            private String Username { get; set; }
            private String Password { get; set; }
            private bool Headless { get; set; }
            private bool Silent { get; set; }
            private bool Verbose { get; set; }
            private String DownloadDirectory { get; set; }
            public String ClubUrl { get; set; }

            private List<String> preservedRoutes = new List<String>();

            public String RoutesFile
            {
                get
                {
                    return Path.Combine(DownloadDirectory, "rwgps_club_routes.csv");
                }
            }
            public String MembersFile
            {
                get
                {
                    return Path.Combine(DownloadDirectory, "rwgps_club_members.csv");
                }
            }

            private String MaxLength(String str, int length)
            {
                return str.Substring(0, Math.Min(str.Length, length));
            }

            private void Click(IWebElement element, int waitMs)
            {
                bool exceptionOccurred = false;
                for (int i = 0; i < 5; ++i)
                {
                    try
                    {
                        element.Click();
                        System.Threading.Thread.Sleep(waitMs);
                    }
                    catch (System.Exception e)
                    {
                        exceptionOccurred = true;
                        if (i == 2)
                        {
                            throw;
                        }
                        else
                        {
                            ShaunIvoryUtilities.ConsoleUtilities.PrintToConsole("    <f:b>Click<f:x>: <f:f>Exception \"<f:x><f:c>{0}<f:x><f:f>\" occurred.  <f:e>Retrying<f:x>.\n", MaxLength(e.Message, 60));
                            System.Threading.Thread.Sleep(2000);
                        }
                    }
                    if (!exceptionOccurred)
                    {
                        break;
                    }
                }
            }

            private void OpenUrl(ChromeDriver driver, String url, int waitMs)
            {
                bool exceptionOccurred = false;
                for (int i = 0; i < 5; ++i)
                {
                    try
                    {
                        driver.Url = url;
                        System.Threading.Thread.Sleep(waitMs);
                    }
                    catch (System.Exception e)
                    {
                        exceptionOccurred = true;
                        if (i == 2)
                        {
                            throw;
                        }
                        else
                        {
                            ShaunIvoryUtilities.ConsoleUtilities.PrintToConsole("    <f:b>OpenUrl<f:x>: <f:f>Exception \"<f:x><f:c>{0}<f:x><f:f>\" occurred.  <f:e>Retrying<f:x>.\n", MaxLength(e.Message, 60));
                            System.Threading.Thread.Sleep(2000);
                        }
                    }
                    if (!exceptionOccurred)
                    {
                        break;
                    }
                }
                if (Verbose)
                {
                    ShaunIvoryUtilities.ConsoleUtilities.PrintToConsole("    Opening \"<f:b>{0}<f:x>\" and waiting <f:a>{1}<f:x> ms\n", url, waitMs);
                }
            }

            private ChromeDriver LogIn()
            {
                // A username must be supplied                
                if (String.IsNullOrEmpty(Username))
                {
                    throw new InvalidOperationException("Username is empty");
                }

                // Password is optional, but we will prompt for it
                String password = Password;
                if (String.IsNullOrEmpty(password))
                {
                    ShaunIvoryUtilities.ConsoleUtilities.PrintToConsole("<f:f>Enter<f:x> <f:b>{0}<f:x> <f:f>password<f:x>: ", ShaunIvoryUtilities.ConsoleUtilities.TerminalURL("https://ridewithgps.com", "rwgps.com"));
                    password = ShaunIvoryUtilities.ConsoleUtilities.ReadPassword();
                }
                if (String.IsNullOrEmpty(password))
                {
                    throw new InvalidOperationException("Password is empty");
                }

                // Create the Chrome Driver
                ChromeOptions options = new ChromeOptions();
                options.AddArgument("no-sandbox");

                if (!Directory.Exists(DownloadDirectory))
                {
                    Directory.CreateDirectory(DownloadDirectory);
                }

                options.AddUserProfilePreference("download.default_directory", DownloadDirectory);
                options.AddUserProfilePreference("download.prompt_for_download", false);
                options.AddUserProfilePreference("disable-popup-blocking", "true");

                ChromeDriverService chromeDriverService = ChromeDriverService.CreateDefaultService();
                if (Headless)
                {
                    options.AddArgument("headless");
                    options.AddArgument("start-maximized");
                    options.AddArgument("window-size=2560,1600");
                }
                if (Silent)
                {
                    chromeDriverService.HideCommandPromptWindow = true;
                    options.AddArgument("--log-level=3");
                }
                ChromeDriver driver = new ChromeDriver(chromeDriverService, options, TimeSpan.FromMinutes(2));

                //Set a page load timeout for 120 seconds
                driver.Manage().Timeouts().PageLoad = TimeSpan.FromSeconds(120);

                // Naviate to the login URL
                OpenUrl(driver, "https://ridewithgps.com/login", 3000);

                // Naviate to the login URL
                //OpenUrl(driver, "https://ridewithgps.com/", 0);

                // Open the login popup and wait a couple seconds
                /*Click(driver.FindElement(By.XPath("//div[@id='navbar-signin']/a")), 2000);*/

                // Send the username, wait, then tab to the password control
                IWebElement usernameField = driver.FindElement(By.XPath("//input[@type='email']"));
                usernameField.SendKeys(Username);
                System.Threading.Thread.Sleep(2000);
                usernameField.SendKeys(Keys.Tab);

                // Send the password, tab to the submit button, wait
                System.Threading.Thread.Sleep(2000);
                IWebElement passwordField = driver.SwitchTo().ActiveElement();
                passwordField.SendKeys(password);
                driver.SwitchTo().ActiveElement().SendKeys(Keys.Tab);
                System.Threading.Thread.Sleep(1000);
                driver.SwitchTo().ActiveElement().SendKeys(Keys.Tab);
                System.Threading.Thread.Sleep(1000);

                // Click the submit button and wait for login to complete
                driver.SwitchTo().ActiveElement().Click();
                System.Threading.Thread.Sleep(5000);

                IList<IWebElement> distance = driver.FindElements(By.XPath("//div[text()='Miles Traveled']"));
                if (distance.Count > 0)
                {
                    ShaunIvoryUtilities.ConsoleUtilities.PrintToConsole("<f:c>WARNING:<f:x> <f:e>Preferences set to Imperial units.<f:x>\n");
                }

                return driver;
            }

            class CustomWebclient : WebClient
            {
                public CustomWebclient() : base()
                {
                }

                public CookieContainer cookieContainer = new CookieContainer();

                protected override WebRequest GetWebRequest(Uri myAddress)
                {
                    WebRequest request = base.GetWebRequest(myAddress);
                    if (request is HttpWebRequest)
                    {
                        (request as HttpWebRequest).CookieContainer = cookieContainer;
                        (request as HttpWebRequest).AllowAutoRedirect = true;
                    }
                    return request;
                }
            }

            private void WaitForDownloadedFile(String path, int maxWaitMs)
            {
                System.Console.WriteLine("Waiting for {0}", path);
                for (int i = 0; i < maxWaitMs; i += 500)
                {
                    if (File.Exists(path))
                    {
                        return;
                    }
                    System.Threading.Thread.Sleep(500);
                }
                ShaunIvoryUtilities.ConsoleUtilities.PrintToConsole("Warning: {0} never materialized\n", path);
            }

            private void DownloadRwgpsDataFiles()
            {
                // Delete old files
                if (File.Exists(RoutesFile))
                {
                    ShaunIvoryUtilities.ConsoleUtilities.PrintToConsole("Deleting old version of <f:f>{0}<f:x>\n", RoutesFile);
                    File.Delete(RoutesFile);
                }
                if (File.Exists(MembersFile))
                {
                    ShaunIvoryUtilities.ConsoleUtilities.PrintToConsole("Deleting old version of <f:f>{0}<f:x>\n", MembersFile);
                    File.Delete(MembersFile);
                }

                ShaunIvoryUtilities.ConsoleUtilities.PrintToConsole("Logging in to <f:b>{0}<f:x>\n", ShaunIvoryUtilities.ConsoleUtilities.TerminalURL("https://ridewithgps.com", "rwgps.com"));
                using (ChromeDriver driver = LogIn())
                {
                    using (var wc = new CustomWebclient())
                    {
                        // Navigate to the routes page
                        OpenUrl(driver, ClubUrl + "routes?", 1000);

                        foreach (var element in driver.FindElements(By.XPath("//a")))
                        {
                            String url = element.GetAttribute("href");
                            if (!String.IsNullOrEmpty(url) && url.Contains("routes.csv"))
                            {
                                ShaunIvoryUtilities.ConsoleUtilities.PrintToConsole("Downloading route information from {0}\n", url);
                                Click(element, 0);
                                break;
                            }
                        }
                        WaitForDownloadedFile(RoutesFile, 20000);

                        bool membersFound = false;

                        // Navigate to members page
                        OpenUrl(driver, ClubUrl + "members?", 1000);

                        // Click on the members.csv link to download the file
                        foreach (var element in driver.FindElements(By.XPath("//a[@title='Export CSV']")))
                        {
                            String url = element.GetAttribute("href");
                            if (url.Contains("members.csv"))
                            {
                                ShaunIvoryUtilities.ConsoleUtilities.PrintToConsole("Downloading member information\n");
                                Click(element, 0);
                                membersFound = true;
                                break;
                            }
                        }
                        if (membersFound)
                        {
                            WaitForDownloadedFile(MembersFile, 20000);
                        }
                    }
                }
            }
            private void DownloadArchivedRoutes()
            {
                ShaunIvoryUtilities.ConsoleUtilities.PrintToConsole("Logging in to <f:b>{0}<f:x>\n", ShaunIvoryUtilities.ConsoleUtilities.TerminalURL("https://ridewithgps.com", "rwgps.com"));
                using (ChromeDriver driver = LogIn())
                {
                    using (var wc = new CustomWebclient())
                    {
                        // Navigate to the club page                        
                        OpenUrl(driver, ClubUrl, 1000);

                        // Sign into the club
                        Click(driver.FindElement(By.XPath("//button[contains(text(), 'Sign into Club')]")), 4000);

                        /*// Sign into the club
                        Click(driver.FindElement(By.XPath("//div[@id='profile-button']/a")), 2000);

                        //IWebElement e = driver.FindElement(By.XPath("//div[text()='RUSA Perm Routes Work Acct']/../.."));
                        System.Console.WriteLine("Element type: {0}", driver.FindElement(By.XPath("//div[text()='RUSA Perm Routes Work Acct']/../../..")).TagName);
                        System.Console.WriteLine("Element type: {0}", driver.FindElement(By.XPath("//div[text()='RUSA Perm Routes Work Acct']/../..")).TagName);
                        System.Console.WriteLine("Element type: {0}", driver.FindElement(By.XPath("//div[text()='RUSA Perm Routes Work Acct']/..")).TagName);

                        IWebElement e = driver.FindElement(By.XPath("//div[text()='RUSA Perm Routes Work Acct']"));
                        Actions action = new Actions(driver);
                        action.MoveToElement(e).Perform();
                        System.Threading.Thread.Sleep(5000);
                        Click(e, 5000);
                        System.Threading.Thread.Sleep(10000);
                        */

                        // Navigate to backups
                        OpenUrl(driver, ClubUrl + "backups", 3000);

                        if (!Directory.Exists(DownloadDirectory))
                        {
                            Directory.CreateDirectory(DownloadDirectory);
                        }

                        foreach (var element in driver.FindElements(By.XPath("//div[@id='club_backups']/div[@class='indent']/ul/li/a")))
                        {
                            String localFileName = Path.Combine(DownloadDirectory, element.Text);
                            if (!File.Exists(localFileName))
                            {
                                Click(element, 0);
                                ShaunIvoryUtilities.ConsoleUtilities.PrintToConsole("Downloading <f:f>{0}<f:x>\n", localFileName);
                                WaitForDownloadedFile(localFileName, 180000);
                            }
                            else
                            {
                                ShaunIvoryUtilities.ConsoleUtilities.PrintToConsole("Already exists: <f:f>{0}<f:x>\n", localFileName);
                            }
                        }
                        System.Threading.Thread.Sleep(10000);
                    }
                }
            }

            string GetRouteIdFromUrl(String url)
            {
                Uri uri = new Uri(url);
                String host = uri.Host.ToLower();
                if (host == "ridewithgps.com" || host == "www.ridewithgps.com")
                {
                    String path = uri.AbsolutePath.ToLower();
                    if (path.StartsWith("/routes/"))
                    {
                        path = path.Replace("/routes/", "");
                        String routeId = path;
                        return routeId;
                    }
                }
                return null;
            }
            private void DeleteRoute(ChromeDriver driver, String url)
            {
                OpenUrl(driver, url, 5000);
                IReadOnlyCollection<IWebElement> pageNotFoundElement = driver.FindElements(By.XPath("//h1[text() = 'Error (404 not found)']"));
                if (pageNotFoundElement != null && pageNotFoundElement.Count > 0)
                {
                    ShaunIvoryUtilities.ConsoleUtilities.PrintToConsole("Route already deleted\n", url);
                    return;
                }

                IReadOnlyCollection<IWebElement> popupButton = driver.FindElements(By.XPath("//div[text() = 'OK']"));
                if (popupButton != null && popupButton.Count > 0)
                {
                    Click(popupButton.ElementAt(0), 2000);

                    Click(driver.FindElement(By.XPath("//button[text() = 'More']")), 2000);
                    Click(driver.FindElement(By.XPath("//li/a[text() = 'Delete']")), 2000);
                    foreach (IWebElement element in driver.FindElements(By.XPath("//a")))
                    {
                        if (element.Text.Trim() == "Permanently Delete Route")
                        {
                            Click(element, 2000);
                            break;
                        }
                    }
                }
            }

            private void DeleteRoutes(String[] routeListFiles)
            {
                ShaunIvoryUtilities.ConsoleUtilities.PrintToConsole("Logging in to <f:b>{0}<f:x>\n", ShaunIvoryUtilities.ConsoleUtilities.TerminalURL("https://ridewithgps.com", "rwgps.com"));
                using (ChromeDriver driver = LogIn())
                {
                    using (var wc = new CustomWebclient())
                    {
                        // Navigate to the club page
                        OpenUrl(driver, ClubUrl, 1000);

                        // Sign into the club
                        Click(driver.FindElement(By.XPath("//button[contains(text(), 'Sign into Club')]")), 4000);

                        foreach (String routeListFile in routeListFiles)
                        {

                            ShaunIvoryUtilities.ConsoleUtilities.PrintToConsole("Processing file <f:f>{0}<f:x>\n", ShaunIvoryUtilities.ConsoleUtilities.TerminalURL(new System.Uri(routeListFile).AbsoluteUri, routeListFile));
                            foreach (String url in File.ReadAllLines(routeListFile))
                            {
                                String routeId = GetRouteIdFromUrl(url);
                                if (!preservedRoutes.Contains(routeId))
                                {
                                    ShaunIvoryUtilities.ConsoleUtilities.PrintToConsole("Deleting <f:b>{0}<f:x>\n", ShaunIvoryUtilities.ConsoleUtilities.TerminalURL(url, url));
                                    int retryCount = 0;
                                    while (true)
                                    {
                                        try
                                        {
                                            OpenUrl(driver, url, 5000);
                                            IReadOnlyCollection<IWebElement> pageNotFoundElement = driver.FindElements(By.XPath("//h1[text() = 'Error (404 not found)']"));
                                            if (pageNotFoundElement != null && pageNotFoundElement.Count > 0)
                                            {
                                                ShaunIvoryUtilities.ConsoleUtilities.PrintToConsole("Route already deleted\n", url);
                                                break;
                                            }

                                            IReadOnlyCollection<IWebElement> popupButton = driver.FindElements(By.XPath("//div[text() = 'OK']"));
                                            if (popupButton != null && popupButton.Count > 0)
                                            {
                                                Click(popupButton.ElementAt(0), 2000);
                                            }

                                            Click(driver.FindElement(By.XPath("//label[text() = 'More']")), 2000);
                                            Click(driver.FindElement(By.XPath("//li/a[text() = 'Delete']")), 2000);
                                            foreach (IWebElement element in driver.FindElements(By.XPath("//a")))
                                            {
                                                if (element.Text.Trim() == "Permanently Delete Route")
                                                {
                                                    Click(element, 2000);
                                                    break;
                                                }
                                            }
                                            break;
                                        }
                                        catch (Exception e)
                                        {
                                            ShaunIvoryUtilities.ConsoleUtilities.PrintToConsole("<f:c>Exception <f:f>{0}<f:x>\n", e.Message);
                                            retryCount++;
                                            if (retryCount > 5)
                                            {
                                                throw;
                                            }
                                        }
                                    }
                                }
                                else
                                {
                                    ShaunIvoryUtilities.ConsoleUtilities.PrintToConsole("<f:c>Warning<f:x>: Skipping preserved route <f:b>{0}<f:x>\n", ShaunIvoryUtilities.ConsoleUtilities.TerminalURL(url, url));
                                }
                            }
                        }
                    }
                }
            }

            int GetElevationFromRoute(ChromeDriver driver)
            {
                int result = 0;
                var elevationElement = driver.FindElement(By.XPath("//*[local-name() = 'svg']/*[local-name() = 'path'][@d='M272 112V96h-32v144H96v32h144v144h32V272h144v-32H272z']/../../span"));
                if (elevationElement != null)
                {
                    string elevationText = elevationElement.Text;

                    if (!elevationText.EndsWith("m"))
                    {
                        throw new Exception(String.Format("{0} doesn't appear to be a valid elevation", elevationText));
                    }
                    result = int.Parse(elevationText.Replace("m", "").Replace(",", "").Trim());
                }
                return result;
            }
            private IWebElement GetFirstMatchingElement(ISearchContext driver, By by)
            {
                IWebElement result = null;
                IReadOnlyCollection<IWebElement> elements = driver.FindElements(by);
                if (elements.Count >= 1)
                {
                    result = elements.ElementAt(0);
                }
                return result;
            }


            int CheckRouteForElevationChange(ChromeDriver driver, int index, String url, String title, int elevationBeforeCopy)
            {
                Actions actions = new Actions(driver);

                // Open the route URL
                OpenUrl(driver, url, 5000);
                System.Console.WriteLine("{0}. Processing \"{1}\": {2}", index, title, url);

                int elevationAfterCopy = 0;

                //var moreMenuElement = driver.FindElement(By.XPath("//button[text() = 'More']"));
                var moreMenuElement = GetFirstMatchingElement(driver, By.XPath("//button[text() = 'More']"));
                if (moreMenuElement != null)
                {
                    Click(moreMenuElement, 1000);

                    var copyElement = driver.FindElement(By.XPath("//a[text() = 'Copy to My Routes']"));
                    Click(copyElement, 1000);

                    var routeNameElement = driver.FindElement(By.XPath("//input[@id='route-name']"));
                    actions.MoveToElement(routeNameElement).Click().Build().Perform();
                    routeNameElement.Clear();
                    routeNameElement.SendKeys(title + " (elevation test)");

                    var accountElement = driver.FindElement(By.XPath("//select[@id='user-id']"));
                    actions.MoveToElement(accountElement).Click().Build().Perform();
                    SelectElement select = new SelectElement(accountElement);
                    select.SelectByText("RUSA Perm Routes Work Acct");
                    //select.SelectByText("Personal");

                    var copyButton = driver.FindElement(By.XPath("//a[text() = 'Copy']"));
                    //var copyButton = driver.FindElement(By.XPath("//a[text() = 'Copy to My Routes']"));
                    Click(copyButton, 5000);

                    //var viewMyCopyButton = driver.FindElement(By.XPath("//a[text() = 'View My Copy']"));
                    var viewMyCopyButton = driver.FindElement(By.XPath("//a[text() = 'View Route']"));
                    Click(viewMyCopyButton, 5000);

                    elevationAfterCopy = GetElevationFromRoute(driver);
                }
                return elevationAfterCopy;
            }

            class Route
            {
                public String Url { get; set; }
                public String Title { get; set; }
                public int ElevationBefore { get; set; }
                public int ElevationAfter { get; set; }
            }

            public static int ExtractRouteIdFromRouteTitle(string input)
            {
                var match = Regex.Match(input, @"#0*(\d+)");
                if (match.Success)
                {
                    return int.Parse(match.Groups[1].Value);
                }
                else
                {
                    return 0;
                }
            }

            void GetElevationForRoutes(String elevationNeededListPath)
            {
                using (ChromeDriver driver = LogIn())
                {
                    using (var wc = new CustomWebclient())
                    {
                        List<Route> routesList = new List<Route>();
                        using (var membersStream = new FileStream(elevationNeededListPath, FileMode.Open))
                        {
                            using (TextFieldParser textFieldParser = new TextFieldParser(membersStream))
                            {
                                textFieldParser.SetDelimiters(new string[] { "," });
                                textFieldParser.HasFieldsEnclosedInQuotes = true;

                                // Read all the records
                                while (!textFieldParser.EndOfData)
                                {
                                    String[] fields = textFieldParser.ReadFields();
                                    String url = fields[1];
                                    int elevationBefore = int.Parse(fields[2]);
                                    int expectedElevationAfter = int.Parse(fields[3]);
                                    OpenUrl(driver, url, 5000);
                                    int actualElevationAfter = GetElevationFromRoute(driver);
                                    System.Console.WriteLine("Route: {0}, Before: {1}, Expected: {2}, Actual: {3}", url, elevationBefore, expectedElevationAfter, actualElevationAfter);
                                    if (actualElevationAfter != expectedElevationAfter)
                                    {
                                        System.Console.WriteLine("  Unexpected mismatch!");
                                    }
                                }
                            }
                        }
                    }
                }
            }

            void IdentifyRoutesWithElevationChanges(String routesCsvFilePath, String elevationNeededListPath, String historyFilePath)
            {
                using (ChromeDriver driver = LogIn())
                {
                    using (var wc = new CustomWebclient())
                    {
                        List<String> alreadyProcessedFilesList = new List<String>();
                        if (File.Exists(historyFilePath))
                        {
                            foreach (String url in System.IO.File.ReadAllLines(historyFilePath))
                            {
                                alreadyProcessedFilesList.Add(url);
                            }
                        }
                        List<Route> routesList = new List<Route>();
                        using (var membersStream = new FileStream(routesCsvFilePath, FileMode.Open))
                        {
                            using (TextFieldParser textFieldParser = new TextFieldParser(membersStream))
                            {
                                textFieldParser.SetDelimiters(new string[] { "," });
                                textFieldParser.HasFieldsEnclosedInQuotes = true;

                                Dictionary<String, int> fieldToIndexMap = new Dictionary<String, int>();

                                // Read the column names and create the column name index map
                                string[] fieldNames = textFieldParser.ReadFields();
                                for (int i = 0; i < fieldNames.Length; ++i)
                                {
                                    fieldToIndexMap[fieldNames[i]] = i;
                                }

                                // Read all the records
                                while (!textFieldParser.EndOfData)
                                {
                                    String[] fields = textFieldParser.ReadFields();

                                    String currentUrl = fields[fieldToIndexMap["Route URL"]];
                                    if (!alreadyProcessedFilesList.Contains(currentUrl))
                                    {
                                        Route route = new Route();
                                        route.Url = currentUrl;
                                        route.Title = fields[fieldToIndexMap["Route name"]];
                                        route.ElevationBefore = int.Parse(fields[fieldToIndexMap["Elevation gain"]]);
                                        routesList.Add(route);
                                    }
                                }
                            }
                        }
                        System.Console.WriteLine("There are {0} unprocessed routes", routesList.Count);

                        List<Route> updatesNeededList = new List<Route>();
                        for (int i = 0; i < 50 && i < routesList.Count; ++i)
                        {
                            routesList[i].ElevationAfter = CheckRouteForElevationChange(driver, i + 1, routesList[i].Url, routesList[i].Title, routesList[i].ElevationBefore);
                            if (routesList[i].ElevationAfter != 0)
                            {
                                if (routesList[i].ElevationBefore != routesList[i].ElevationAfter)
                                {
                                    System.Console.WriteLine("   Update needed: Before: {0}, After: {1}", routesList[i].ElevationBefore, routesList[i].ElevationAfter);
                                    updatesNeededList.Add(routesList[i]);
                                }
                            }
                            else
                            {
                                System.Console.WriteLine("Route: {0} might not exist. Ignoring.", routesList[i].Url);
                            }
                            alreadyProcessedFilesList.Add(routesList[i].Url);
                        }

                        using (var logFile = new StreamWriter(elevationNeededListPath, true))
                        {
                            foreach (var route in updatesNeededList)
                            {
                                int routeId = ExtractRouteIdFromRouteTitle(route.Title);
                                if (routeId != 0)
                                {
                                    logFile.WriteLine("{0},{1},{2},{3}", routeId, route.Url, route.ElevationBefore, route.ElevationAfter);
                                }
                            }
                        }
                        using (var alreadyProcessed = new StreamWriter(historyFilePath))
                        {
                            foreach (var url in alreadyProcessedFilesList)
                            {
                                alreadyProcessed.WriteLine(url);
                            }
                        }
                    }
                }
            }

            public static void LaunchUrl(string url)
            {
                try
                {
                    Process.Start(new ProcessStartInfo
                    {
                        FileName = url,
                        UseShellExecute = true
                    });
                }
                catch (Exception ex)
                {
                    // Log or handle gracefully
                    Console.WriteLine($"Could not open browser: {ex.Message}");
                }
            }

            void OpenElevationNeededRoutes(String elevationNeededListPath)
            {
                using (var elevationNeededStream = new FileStream(elevationNeededListPath, FileMode.Open))
                {
                    using (TextFieldParser textFieldParser = new TextFieldParser(elevationNeededStream))
                    {
                        textFieldParser.SetDelimiters(new string[] { "," });
                        textFieldParser.HasFieldsEnclosedInQuotes = true;

                        // Read all the records
                        while (!textFieldParser.EndOfData)
                        {
                            String[] fields = textFieldParser.ReadFields();
                            String url = fields[1] + "/edit";
                            LaunchUrl(url);
                        }
                    }
                }
            }

            void AddPreservedRoute(String routeId)
            {
                preservedRoutes.Add(routeId);
            }

            public void ProcessArguments(String[] args)
            {
                foreach (var currentArg in ShaunIvoryUtilities.MultiArgumentList.LoadAllArguments(args))
                {
                    switch (currentArg.Command.ToLower())
                    {
                        case "username":
                            Username = currentArg.Argument(0);
                            break;

                        case "password":
                            Password = currentArg.Argument(0);
                            break;

                        case "cluburl":
                            ClubUrl = currentArg.Argument(0);
                            break;

                        case "headless":
                            Headless = bool.Parse(currentArg.Argument(0));
                            break;

                        case "silent":
                            Silent = bool.Parse(currentArg.Argument(0));
                            break;

                        case "verbose":
                            Verbose = bool.Parse(currentArg.Argument(0));
                            break;

                        case "downloaddirectory":
                            DownloadDirectory = currentArg.Argument(0);
                            break;

                        case "downloaddatafiles":
                            DownloadRwgpsDataFiles();
                            break;

                        case "downloadarchivedroutes":
                            DownloadArchivedRoutes();
                            break;

                        case "identifyrouteswithelevationchanges":
                            IdentifyRoutesWithElevationChanges(currentArg.Argument(0), currentArg.Argument(1), currentArg.Argument(2));
                            break;

                        case "getelevationforroutes":
                            GetElevationForRoutes(currentArg.Argument(0));
                            break;

                        case "openelevationneededroutes":
                            OpenElevationNeededRoutes(currentArg.Argument(0));
                            break;

                        case "deleteroutes":
                            DeleteRoutes(currentArg.Arguments);
                            break;

                        case "preservedroute":
                            AddPreservedRoute(currentArg.Argument(0));
                            break;

                        default:
                            ShaunIvoryUtilities.ConsoleUtilities.PrintToConsole("Unrecognized switch: {0}\n", currentArg.Command);
                            break;
                    }
                }
            }

            public PermAccountDownloader()
            {
                DownloadDirectory = Path.Combine(KnownFolders.Downloads.Path, "Selenium");
            }

        }
        static void Main(string[] args)
        {
            ShaunIvoryUtilities.TimeUtilities.Timer timer = new ShaunIvoryUtilities.TimeUtilities.Timer();
            PermAccountDownloader permAccountDownloader = new PermAccountDownloader();
            permAccountDownloader.ProcessArguments(args);
            ShaunIvoryUtilities.ConsoleUtilities.PrintToConsole("\n<f:f>Processing completed at <f:a>{0}<f:x><f:f>:<f:x> <f:x><f:e>{1}<f:x>\n", DateTime.Now.ToString(@"MM\/dd\/yyyy HH:mm"), timer.Elapsed());
        }
    }
}
