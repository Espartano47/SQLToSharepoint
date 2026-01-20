using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace testtosharepoint.Models
{
    public class SharePointSettings
    {
        public string TenantId { get; set; } = string.Empty;
        public string ClientId { get; set; } = string.Empty;
        public string ClientSecret { get; set; } = string.Empty;
        public string HostName { get; set; } = string.Empty;
        public string SitePath { get; set; } = string.Empty;
    }
}