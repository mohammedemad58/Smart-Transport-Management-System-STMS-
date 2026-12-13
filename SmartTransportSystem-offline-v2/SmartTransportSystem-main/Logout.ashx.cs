using System;
using System.Web;
using System.Web.SessionState;

namespace car_WebApplication1
{
    /// <summary>
    /// Signs out ANY user (admin, driver, garage writer ...). It is a plain GET handler, so it does not
    /// depend on a postback, on page validators, or on the permission checks of the current page.
    /// </summary>
    public class LogoutHandler : IHttpHandler, IRequiresSessionState
    {
        public bool IsReusable { get { return false; } }

        public void ProcessRequest(HttpContext context)
        {
            // never cache: the Back button must not show a signed-in page
            context.Response.Cache.SetCacheability(HttpCacheability.NoCache);
            context.Response.Cache.SetNoStore();
            context.Response.Cache.SetExpires(DateTime.UtcNow.AddDays(-1));

            if (context.Session != null)
            {
                context.Session.Clear();
                context.Session.Abandon();
            }

            // drop the session cookie so the next login starts with a brand-new session
            HttpCookie sessionCookie = new HttpCookie("ASP.NET_SessionId", "");
            sessionCookie.Expires = DateTime.UtcNow.AddYears(-1);
            sessionCookie.Path = "/";
            context.Response.Cookies.Add(sessionCookie);

            context.Response.Redirect("~/Login.aspx", false);
            context.ApplicationInstance.CompleteRequest();
        }
    }
}
