using Azure.Identity;
using Microsoft.Graph;
using Microsoft.Graph.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using testtosharepoint.Models;


namespace testtosharepoint.Services
{
    public class SharePointService
    {
        private readonly GraphServiceClient _graph;
        private readonly SharePointSettings _settings;

        public SharePointService(SharePointSettings settings)
        {
            _settings = settings;


            var credential = new ClientSecretCredential(
                _settings.TenantId,
                _settings.ClientId,
                _settings.ClientSecret
            );

            _graph = new GraphServiceClient(credential);
        }

            // SITE & LISTS
            public async Task<string> GetSiteId()
        {
            var site = await _graph
                .Sites[$"{_settings.HostName}:{_settings.SitePath}"]
                .GetAsync();

            return site.Id!;
        }

        public async Task<string> GetListId(string siteId, string listName)
        {
            var lists = await _graph
                .Sites[siteId]
                .Lists
                .GetAsync();

            var list = lists.Value!
                .FirstOrDefault(l => l.DisplayName == listName);

            if (list == null)
                throw new Exception($"Lista '{listName}' no encontrada");

            return list.Id!;
        }
 
        // HELPERS
        private async Task<ListItem?> GetItemByTitle(
            string siteId,
            string listId,
            string title)
        {
            var items = await _graph
                .Sites[siteId]
                .Lists[listId]
                .Items
                .GetAsync(c =>
                {
                    c.QueryParameters.Expand = new[] { "fields" };
                });

            return items.Value!
                .FirstOrDefault(i =>
                    i.Fields?.AdditionalData != null &&
                    i.Fields.AdditionalData.TryGetValue("Title", out var t) &&
                    t?.ToString() == title
                );
        }

        private async Task<ListItem?> GetItemByTitle2(
            string siteId,
            string listId,
            string title,
            string TipoMaquina)
        {
            var items = await _graph
                .Sites[siteId]
                .Lists[listId]
                .Items
                .GetAsync(c =>
                {
                    c.QueryParameters.Expand = new[] { "fields" };
                });

            return items.Value!
                .FirstOrDefault(i =>
                    i.Fields?.AdditionalData != null &&
                    i.Fields.AdditionalData.TryGetValue("Title", out var t) &&
                    t?.ToString() == title &&
                    i.Fields.AdditionalData.TryGetValue("tipoMaquina", out var tm) &&
                    tm?.ToString() == TipoMaquina
                );
        }



        private async Task<ListItem?> GetItemByTitle3(
        string siteId,
        string listId,
        string title,
        string TipoMaquina)
        {
            var items = await _graph
                .Sites[siteId]
                .Lists[listId]
                .Items
                .GetAsync(c =>
                {
                    c.QueryParameters.Expand = new[] { "fields" };
                });

            return items.Value!
                .FirstOrDefault(i =>
                    i.Fields?.AdditionalData != null &&
                    i.Fields.AdditionalData.TryGetValue("Title", out var t) &&
                    t?.ToString() == title &&
                    i.Fields.AdditionalData.TryGetValue("Tanda", out var tm) &&
                    tm?.ToString() == TipoMaquina
                );
        }

        //REPORT MANAGER ENERGIA
        public async Task UpsertItemEnergy(
            string siteId,
            string listId,
            string title,
            object? valor)
        {
            // Convertir a decimal? (null si no es convertible)
            decimal? valorNumerico = null;

            if (valor != null)
            {
                try
                {
                    valorNumerico = Convert.ToDecimal(valor);
                }
                catch
                {
                    valorNumerico = null; // evita que rompa si viene un valor inválido
                }
            }

            var item = await GetItemByTitle(siteId, listId, title);

            if (item == null)
            {
                await _graph
                    .Sites[siteId]
                    .Lists[listId]
                    .Items
                    .PostAsync(new ListItem
                    {
                        Fields = new FieldValueSet
                        {
                            AdditionalData = new Dictionary<string, object>
                            {
                        { "Title", title },
                        { "Valor", valorNumerico } // 👈 ahora es numérico
                            }
                        }
                    });
            }
            else
            {
                await _graph
                    .Sites[siteId]
                    .Lists[listId]
                    .Items[item.Id!]
                    .Fields
                    .PatchAsync(new FieldValueSet
                    {
                        AdditionalData = new Dictionary<string, object>
                        {
                    { "Valor", valorNumerico } // 👈 ahora es numérico
                        }
                    });
            }
        }

 
        //REPORT MANAGER
 
        public async Task UpsertItem(
            string siteId,
            string listId,
            string title,
            object? valor)
        {
            var item = await GetItemByTitle(siteId, listId, title);

            if (item == null)
            {
                await _graph
                    .Sites[siteId]
                    .Lists[listId]
                    .Items
                    .PostAsync(new ListItem
                    {
                        Fields = new FieldValueSet
                        {
                            AdditionalData = new Dictionary<string, object>
                            {
                                { "Title", title },
                                { "Valor", valor?.ToString() ?? string.Empty }
                            }
                        }
                    });
            }
            else
            {
                await _graph
                    .Sites[siteId]
                    .Lists[listId]
                    .Items[item.Id!]
                    .Fields
                    .PatchAsync(new FieldValueSet
                    {
                        AdditionalData = new Dictionary<string, object>
                        {
                            { "Valor", valor?.ToString() ?? string.Empty }
                        }
                    });
            }
        }


  
        // MAQUINAS PADS
 
        public async Task UpsertMaquina(
            string siteId,
            string listId,
            MaquinaPads m)
        {
            var title = m.MACH.ToString();
            var tipoMaquina = m.TipoMaquina.ToString();
            var item = await GetItemByTitle2(siteId, listId, title, tipoMaquina);

            Dictionary<string, object> BuildFields(bool includeTitle)
            {
                var d = new Dictionary<string, object>();

                if (includeTitle)
                    d["Title"] = title;

                if (m.Total_LBS != null)
                    d["Total_LBS"] = m.Total_LBS.ToString();

                if (tipoMaquina != null)
                    d["tipoMaquina"] = tipoMaquina;

                if (m.Lotes != null)
                    d["Lotes"] = m.Lotes.ToString();

                if (m.Eficiencia != null)
                    d["Eficiencia"] = m.Eficiencia.ToString();

                if (m.EficienciaS != null)
                    d["EficienciaS"] = m.EficienciaS.ToString();

                return d;
            }

            if (item == null)
            {
                // CREATE
                await _graph
                    .Sites[siteId]
                    .Lists[listId]
                    .Items
                    .PostAsync(new ListItem
                    {
                        Fields = new FieldValueSet
                        {
                            AdditionalData = BuildFields(includeTitle: true)
                        }
                    });
            }
            else
            {
                var fields = BuildFields(includeTitle: false);

                if (fields.Count == 0)
                    return;

                await _graph
                    .Sites[siteId]
                    .Lists[listId]
                    .Items[item.Id!]
                    .Fields
                    .PatchAsync(new FieldValueSet
                    {
                        AdditionalData = fields
                    });
            }
        }
            public async Task UpsertSemana(
            string siteId,
            string listId,
            LibrasSemana m)
            {
                var title = m.DiaSemana ;
                var tanda = m.Tanda;

                var item = await GetItemByTitle3(siteId, listId, title, tanda);

                Dictionary<string, object> BuildFields(bool includeTitle)
            {
                var d = new Dictionary<string, object>();

                if (includeTitle)
                 d["Title"] = title;

                d["Tanda"] = tanda;

                d["Libras"] = m.Libras;

                d["ConsumoKWH"] = m.ConsumoKWH;

                d["KWH_Libra"] = m.KWH_por_Libra;

                return d;
            }

            if (item == null)
            {
                await _graph
                    .Sites[siteId]
                    .Lists[listId]
                    .Items
                    .PostAsync(new ListItem
                    {
                        Fields = new FieldValueSet
                        {
                            AdditionalData = BuildFields(includeTitle: true)
                        }
                    });
            }
            else
            {
                await _graph
                    .Sites[siteId]
                    .Lists[listId]
                    .Items[item.Id!]
                    .Fields
                    .PatchAsync(new FieldValueSet
                    {
                        AdditionalData = BuildFields(includeTitle: false)
                    });
            }
        }

    }
}