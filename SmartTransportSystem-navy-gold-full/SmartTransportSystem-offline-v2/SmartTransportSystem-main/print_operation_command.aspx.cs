using System;
using System.Web.UI;

namespace car_WebApplication1
{
    public partial class print_operation_command : System.Web.UI.Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            // This page does not use Site.master, so it needs its own login check.
            AuthHelper.EnsureLoggedIn(this.Page);
        }
    }
}
