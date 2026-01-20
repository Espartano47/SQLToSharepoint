using Microsoft.Data.SqlClient;
using testtosharepoint.Models;
using System;
using System.Collections.Generic;

namespace testtosharepoint.Services
{
    public class SqlService
    {
        private const string ConnPads =
            "Server=10.106.16.26;Database=drpantallas;Trusted_Connection=True;TrustServerCertificate=True;Encrypt=False;";


        // LIBRAS PADS
        public Dictionary<string, object> LeerDatosLibrasPads()
        {
            using var conn = new SqlConnection(ConnPads);
            conn.Open();

            var cmd = new SqlCommand(
                "SELECT    FLOOR(LibrasLiberadas)  AS LibrasLiberadas,   FLOOR(Proyeccion)       AS Proyeccion,   FLOOR(Meta)             AS Meta,   FLOOR(LibrasSecadoras)  AS LibrasSecadoras,   FLOOR(DetrasPads)       AS DetrasPads,   FLOOR(DetrasSecadoras)  AS DetrasSecadoras,   (         SELECT FLOOR(SUM(TRY_CAST(POUNDS AS FLOAT))   )   FROM [drpantallas].[dbo].[prodComp]     ) AS compLibras,  (   SELECT sum(cast(LBS as decimal(10,0))) as lbs  FROM [drpantallas].[dbo].[prodFinishing]  WHERE STATUS = '51') AS LibrasVB,(SELECT sum(cast(LBS as decimal(10,0))) as lbs FROM [drpantallas].[dbo].[prodFinishing]  WHERE STATUS = '57') AS BleachLibras,(SELECT sum(Libras) as TotalLibras  FROM [Consultas].[dbo].[LibrasKnitting]) as Librasknitting,(SELECT Floor(Libras)  FROM [drpantallas].[dbo].[ProductionPounds]) as LibrasSemana  FROM [drpantallas].[SLJ].[vDashboardPadsValues];",
                conn
            );

            using var reader = cmd.ExecuteReader();
            if (!reader.Read()) return new();

            var data = new Dictionary<string, object>();
            for (int i = 0; i < reader.FieldCount; i++)
                data[reader.GetName(i)] = reader.GetValue(i);

            return data;
        }


        public Dictionary<string, object> LeerDatosEnergía()
        {
            using var conn = new SqlConnection(ConnPads);
            conn.Open();

            var cmd = new SqlCommand(
                "SELECT TOP (1)      [Row],     [Time],       [Quality],       [Amps_Avg],       [AmpsA],       [AmpsB],       [AmpsC],       [Freq_Hz],       [KVA_Real],       [KVAR_Real],       [KW_Real],       [PowerFactor],       [KWH_Total],       [KVAH_Total],       [KVARH_Total],       [THDIA],       [THDIB],       [THDIC],       [THDVAB],       [THDVBC],       [Volts_Avg],       [VoltsAB],       [VoltsBC],       [VoltsCA] FROM [DRAPP003V].[MVSwitchgear].[dbo].[vw_PQMII] ORDER BY [Time] DESC;",
                conn
            );

            using var reader = cmd.ExecuteReader();
            if (!reader.Read()) return new();

            var data = new Dictionary<string, object>();
            for (int i = 0; i < reader.FieldCount; i++)
                data[reader.GetName(i)] = reader.GetValue(i);

            return data;
        }

        /// LIBRAS SEMANA
        public List<LibrasSemana> LeerTablalibras()
        {
            var list = new List<LibrasSemana>();

            using var conn = new SqlConnection(ConnPads);
            conn.Open();

            var cmd = new SqlCommand("""
            Select 
            CAST(FLOOR(LibrasTotales) AS VARCHAR(50)) AS Libras,
            Tanda, 
            DiaSemana,
            CAST(FLOOR(ConsumoKWH) AS VARCHAR(50)) AS ConsumoKWH,
            CAST(ROUND(kWH_por_Libra, 4) AS VARCHAR(50)) AS kWH_por_Libra
            from VLibrasSemanaConsumoEnergia;
            """, conn);

            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                list.Add(new LibrasSemana
                {
                    Libras = reader.GetString(0),
                    Tanda = reader.GetString(1),
                    DiaSemana = reader.GetString(2),
                    ConsumoKWH = reader.GetString(3),
                    KWH_por_Libra = reader.GetString(4)
                });
            }

            return list;
        }

        //// TABLA PADS
        public List<MaquinaPads> LeerTablaPads()
        {
            var list = new List<MaquinaPads>();

            using var conn = new SqlConnection(ConnPads);
            conn.Open();

            var cmd = new SqlCommand("""
                SELECT *,
            CASE 
                WHEN Libras = 0 THEN NULL
                ELSE
                    CAST(
                        (
                            HorasGanadas /
                            (
                                CASE
                                    WHEN DATEPART(HOUR, GETDATE()) > 6 
                                         AND DATEPART(HOUR, GETDATE()) < 19
                                        THEN DATEPART(HOUR, GETDATE()) - 7
                                    WHEN DATEPART(HOUR, GETDATE()) > 6
                                        THEN DATEPART(HOUR, GETDATE()) - 5
                                    ELSE DATEPART(HOUR, GETDATE()) - 19
                                END
                            )
                        ) * 100
                    AS INT)
            END AS Eficiencia2
            FROM [drpantallas].[dbo].[vyProduccionMaquinas];
            """, conn);

            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                list.Add(new MaquinaPads
                {
                    MACH = reader.GetInt32(0),
                    TipoMaquina = reader[1],
                    Total_LBS = reader[2],
                    Lotes = reader[3],
                    Eficiencia = reader[6],
                    EficienciaS = reader[5]
                });
            }

            return list;
        }
        
        // VAPOR BLEACH
        public List<PressureValue> LeerVaporBleach()
        {
            var list = new List<PressureValue>();

            using var conn = new SqlConnection(ConnPads);
            conn.Open();

            var cmd = new SqlCommand("""
                 SELECT TOP(1) 
                 Name,
                 FLOOR(Value) AS Value,
                 Time
                 FROM DRAPP003V.SteamFast.dbo.Pressure
                 WHERE Name = 'Ch12.Hot Water PLC.DyeHeader'
                 ORDER BY Time DESC
            """, conn);

            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                list.Add(new PressureValue
                {
                    Time = reader["Time"] as DateTime?,
                    Value = reader["Value"]
                });
            }

            return list;
        }
  
         //VAPOR SECADORAS
        public List<PressureValue> LeerVaporSecadoras()
        {
            var list = new List<PressureValue>();

            using var conn = new SqlConnection(ConnPads);
            conn.Open();

            var cmd = new SqlCommand("""
                SELECT TOP(1) 
                Name,
                FLOOR(Value) AS Value,
                Time
                FROM DRAPP003V.SteamFast.dbo.Pressure
                WHERE Name = 'Ch12.Hot Water PLC.DryerHeader'
                ORDER BY Time DESC
            """, conn);

            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                list.Add(new PressureValue
                {
                    Time = reader["Time"] as DateTime?,
                    Value = reader["Value"]
                });
            }

            return list;
        }


         //PRESIÓN AIRE
        public List<AireValue> LeerPresionAire()
        {
            var list = new List<AireValue>();

            using var conn = new SqlConnection(ConnPads);
            conn.Open();

            var cmd = new SqlCommand("""
                SELECT TOP 1
                Time AS Date,
                FLOOR(CompressedAir / 10) AS PresionAire
                FROM DRAPP003V.[CUC].[dbo].[CUC]
                ORDER BY Time DESC
            """, conn);

            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                list.Add(new AireValue
                {
                    Date = reader["Date"] as DateTime?,
                    PresionAire = reader["PresionAire"]
                });
            }

            return list;
        }
    }
}
