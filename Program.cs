using System;
using System.IO;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using testtosharepoint.Models;
using testtosharepoint.Services;

namespace testtosharepoint
{
    internal class Program
    {
        static async Task Main(string[] args)
        {
            Console.WriteLine("Iniciando proceso de SQL a SharePoint");

            try
            {
                await EjecutarProceso();
                Console.WriteLine("Proceso finalizado correctamente");
                Environment.Exit(0);
            }
            catch (Exception ex)
            {
                Console.WriteLine("Error en el proceso");
                Console.WriteLine(ex);
                Environment.Exit(1);
            }
        }

        private static async Task EjecutarProceso()
        {
            // ✅ MEJORADO: BasePath más confiable para servidores / jobs
            var configuration = new ConfigurationBuilder()
                .SetBasePath(AppContext.BaseDirectory)
                .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
                .Build();

            var spSettings = configuration.GetSection("SharePoint").Get<SharePointSettings>();

            var sql = new SqlService();
            var sp = new SharePointService(spSettings);

            // SHAREPOINT
            string siteId = await sp.GetSiteId();
            string listReport = await sp.GetListId(siteId, "ReportManager");
            string listPads = await sp.GetListId(siteId, "MaquinasPads");
            string listLibras = await sp.GetListId(siteId, "LibrasSemana");
            string listEnergia = await sp.GetListId(siteId, "DDL_Energia");

            // SQL
            var librasPads = sql.LeerDatosLibrasPads();
            var vaporBleach = sql.LeerVaporBleach();
            var vaporSecadoras = sql.LeerVaporSecadoras();
            var presionAire = sql.LeerPresionAire();
            var maquinas = sql.LeerTablaPads();
            var librasSemana = sql.LeerTablalibras();
            var datosEnergia = sql.LeerDatosEnergía();


            // Libras por maquina
            foreach (var item in librasPads)
            {
                await sp.UpsertItem(siteId, listReport, item.Key, item.Value);
            }
            Console.WriteLine("Libras por maquina");

            // Datos de la energía
            foreach (var item in datosEnergia)
            {
                await sp.UpsertItemEnergy(siteId, listEnergia, item.Key, item.Value);
            }
            Console.WriteLine("Datos de la energía");

            // Datos del Vapor Bleach
            foreach (var r in vaporBleach)
            {
                await sp.UpsertItem(siteId, listReport, "Vapor Bleach", r.Value);
            }
            Console.WriteLine("Datos del Vapor Bleach");

            // Datos del Vapor Secadora
            foreach (var r in vaporSecadoras)
            {
                await sp.UpsertItem(siteId, listReport, "Vapor Secadora", r.Value);
            }
            Console.WriteLine("Vapor Secadora");

            // Datos de la presion del aire
            foreach (var r in presionAire)
            {
                await sp.UpsertItem(siteId, listReport, "Presión Aire", r.PresionAire);
            }
            Console.WriteLine("presion del aire");

            // Datos detalles de las maquinas
            foreach (var m in maquinas)
            {
                await sp.UpsertMaquina(siteId, listPads, m);
            }
            Console.WriteLine("detalles de las maquinas");

            // Libras por semana
            foreach (var m in librasSemana)
            {
                await sp.UpsertSemana(siteId, listLibras, m);
            }
            Console.WriteLine("Libras por semana");


        }
    }
}
