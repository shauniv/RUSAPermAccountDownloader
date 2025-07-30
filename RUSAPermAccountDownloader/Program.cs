using OpenQA.Selenium;
using OpenQA.Selenium.Chrome;
using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using Syroot.Windows.IO;
using System.Linq;
using OpenQA.Selenium.Interactions;
using System.Xml.Linq;
using System.Security.Policy;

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

                        foreach (var element in driver.FindElements(By.XPath("//div[@id='club-routes']/ul/li/a")))
                        {
                            String url = element.GetAttribute("href");
                            if (url.Contains("routes.csv"))
                            {
                                ShaunIvoryUtilities.ConsoleUtilities.PrintToConsole("Downloading route information\n");
                                Click(element, 0);
                                break;
                            }
                        }
                        WaitForDownloadedFile(RoutesFile, 180000);


                        // Navigate to members page
                        OpenUrl(driver, ClubUrl + "members?", 1000);

                        // Click on the members.csv link to download the file
                        foreach (var element in driver.FindElements(By.XPath("//div[@id='club-members']/ul/li/a")))
                        {
                            String url = element.GetAttribute("href");
                            if (url.Contains("members.csv"))
                            {
                                ShaunIvoryUtilities.ConsoleUtilities.PrintToConsole("Downloading member information\n");
                                Click(element, 0);
                                break;
                            }
                        }
                        WaitForDownloadedFile(MembersFile, 180000);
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

                                            Click(driver.FindElement(By.XPath("//div[text() = 'More']")), 2000);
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
