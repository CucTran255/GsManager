using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Linq;
using GsHoangAnh.Api.Models;
using GsHoangAnh.Api.RequestBody;
using Microsoft.Data.SqlClient;

namespace GsHoangAnh.Api
{
    public partial class BaseController
    {
        protected IEnumerable<BodyFoodDayExcel> FormatFoodDayQuantitySQL(string myDate, int mealType, string supplierCode = "")
        {
            string sql = @"
                SELECT
                fd.FoodDate,
                fd.FoodId,
                p.Code as PlaceCode,
				p.NameTw as PlaceNameTw,
				p.NameVi as PlaceNameVi,
                f.NameVi AS FoodNameVi, 
                f.NameTw AS FoodNameTw,
                f.Unit,
                fd.Quantity AS StockQuantity,
                fd.QuantityOrder AS StockQuantityOrder,
                (fd.Quantity - fd.QuantityOrder) AS InventoryQuantity,
                COALESCE(SUM(CASE WHEN fo.ActionType = 1 THEN fod.Quantity ELSE 0 END), 0) AS QuantityHere,
                COALESCE(SUM(CASE WHEN fo.ActionType = 2 THEN fod.Quantity ELSE 0 END), 0) AS QuantityOut,
                COALESCE(SUM(CASE WHEN fo.ActionType = 1 THEN fod.Quantity ELSE 0 END), 0) + 
                COALESCE(SUM(CASE WHEN fo.ActionType = 2 THEN fod.Quantity ELSE 0 END), 0) AS TotalQuantity,
                fd.SupplierCode
                FROM
                    FoodDays fd
                JOIN
                    Foods f ON fd.FoodId = f.Id
                LEFT JOIN
                    FoodOrderDetails fod ON fd.FoodId = fod.FoodId
                LEFT JOIN
                    FoodOrders fo ON fod.OrderCode = fo.Code AND CONVERT(date, fo.OrderDate) = CONVERT(date, fd.FoodDate)
                LEFT JOIN
					Places p on fo.PlaceCode = p.Code
                WHERE
                    CONVERT(date, fd.FoodDate) = @myDate AND fo.MealType = @mealType AND fd.QuantityOrder >= 0";
            sql += (string.IsNullOrWhiteSpace(supplierCode) || supplierCode == "EE") ? " AND (fd.SupplierCode is NULL or fd.SupplierCode ='EE')"
            : " AND fd.SupplierCode = @supplierCode";
            sql += @" GROUP BY
                    fd.FoodDate, fd.FoodId, p.Code, p.NameTw, p.NameVi, f.NameVi, f.NameTw, f.Unit, fd.Quantity, fd.QuantityOrder, fd.SupplierCode";

            var dt = new DataTable();
            using (SqlConnection connection = new SqlConnection(connectionString))
            {
                SqlCommand command = new SqlCommand(sql, connection);
                command.Parameters.AddWithValue("@myDate", myDate);
                command.Parameters.AddWithValue("@mealType", mealType);
                command.Parameters.AddWithValue("@supplierCode", supplierCode);
                connection.Open();

                SqlDataReader reader = command.ExecuteReader();
                try
                {
                    dt.Load(reader);
                    return dt.Rows.OfType<DataRow>().Select(dr => new BodyFoodDayExcel
                    {
                        FoodDate = dr.Field<DateTime>("FoodDate"),
                        MealType = mealType,
                        FoodId = dr.Field<int>("FoodId"),
                        FoodNameVi = dr.Field<string>("FoodNameVi"),
                        FoodNameTw = dr.Field<string>("FoodNameTw"),
                        //
                        PlaceCode = dr.Field<string>("PlaceCode"),
                        PlaceNameVi = dr.Field<string>("PlaceNameVi"),
                        PlaceNameTw = dr.Field<string>("PlaceNameTw"),
                        //
                        Unit = dr.Field<string>("Unit"),
                        StockQuantity = dr.Field<decimal>("StockQuantity"),
                        StockQuantityOrder = dr.Field<decimal>("StockQuantityOrder"),
                        InventoryQuantity = dr.Field<decimal>("InventoryQuantity"),
                        QuantityHere = dr.Field<decimal>("QuantityHere"),
                        QuantityOut = dr.Field<decimal>("QuantityOut"),
                        TotalQuantity = dr.Field<decimal>("TotalQuantity"),
                        SupplierCode = dr.Field<string>("SupplierCode")
                    });
                }
                finally
                {
                    // Always call Close when done reading.
                    reader.Close();
                }
            }
        }

        protected IEnumerable<BodyFoodOrderUserExcel> FormatFoodOrderUser(string myDate, int mealType, string supplierCode = "")
        {
            string sql = @"
                SELECT 
                    CONVERT(date, fo.OrderDate) AS OrderDate,
                    MIN(fo.DiningTime) AS DiningTime,
                    u.CardNo,
                    fo.UserName,
                    u.FullName, 
                    SUM(fo.Total) AS Total
                FROM 
                    FoodOrders fo
                JOIN 
                    Users u ON fo.UserName = u.UserName
                WHERE 
                    CONVERT(date, fo.OrderDate) = @myDate
                    AND fo.MealType = @mealType
                    AND fo.Status = 6";
            sql += (string.IsNullOrWhiteSpace(supplierCode) || supplierCode == "EE") ? " AND (fo.SupplierCode is NULL or fo.SupplierCode ='EE')"
            : " AND fo.SupplierCode = @supplierCode";
            sql += @" GROUP BY 
                    CONVERT(date, fo.OrderDate),
                    u.CardNo,
                    fo.UserName,
                    u.FullName
                ORDER BY 
                    fo.UserName;";

            var dt = new DataTable();
            using (SqlConnection connection = new SqlConnection(connectionString))
            {
                SqlCommand command = new SqlCommand(sql, connection);
                command.Parameters.AddWithValue("@myDate", myDate);
                command.Parameters.AddWithValue("@mealType", mealType);
                command.Parameters.AddWithValue("@supplierCode", supplierCode);
                connection.Open();

                using (SqlDataReader reader = command.ExecuteReader())
                {
                    dt.Load(reader);
                }
            }

            return dt.Rows.OfType<DataRow>().Select(dr => new BodyFoodOrderUserExcel
            {
                OrderDate = dr.Field<DateTime>("OrderDate"),
                DiningTime = dr.Field<string>("DiningTime"),
                CardNo = dr.Field<string>("CardNo"),
                UserName = dr.Field<string>("UserName"),
                FullName = dr.Field<string>("FullName"),
                Total = dr.Field<decimal>("Total")
            });
        }

        protected IEnumerable<BodyFoodOrderUserByPlaceExcel> FormatFoodOrderUserByPlace(string myDate, int mealType, string placeCode)
        {
            string sql = @"
                SELECT 
                    CONVERT(date, fo.OrderDate) AS OrderDate,
                    MIN(fo.DiningTime) AS DiningTime,
                    u.CardNo,
                    fo.UserName,
                    u.FullName, 
                    fo.PlaceCode,
                    p.NameVi,
                    p.NameTw,
                    SUM(fo.Total) AS Total
                FROM 
                    FoodOrders fo
                JOIN 
                    Users u ON fo.UserName = u.UserName
                JOIN 
                    Places p ON fo.PlaceCode = p.Code
                WHERE 
                    CONVERT(date, fo.OrderDate) = @myDate
                    AND fo.MealType = @mealType
                    AND fo.PlaceCode = @placeCode
                    AND fo.Status = 6
                GROUP BY 
                    CONVERT(date, fo.OrderDate),
                    u.CardNo,
                    fo.UserName,
                    u.FullName,
                    fo.PlaceCode,
                    p.NameVi,
                    p.NameTw
                ORDER BY 
                    fo.UserName;";

            var dt = new DataTable();
            using (SqlConnection connection = new SqlConnection(connectionString))
            {
                SqlCommand command = new SqlCommand(sql, connection);
                command.Parameters.AddWithValue("@myDate", myDate);
                command.Parameters.AddWithValue("@mealType", mealType);
                command.Parameters.AddWithValue("@placeCode", placeCode);
                connection.Open();

                using (SqlDataReader reader = command.ExecuteReader())
                {
                    dt.Load(reader);
                }
            }

            return dt.Rows.OfType<DataRow>().Select(dr => new BodyFoodOrderUserByPlaceExcel
            {
                OrderDate = dr.Field<DateTime>("OrderDate"),
                DiningTime = dr.Field<string>("DiningTime"),
                CardNo = dr.Field<string>("CardNo"),
                UserName = dr.Field<string>("UserName"),
                FullName = dr.Field<string>("FullName"),
                Total = dr.Field<decimal>("Total"),
                //
                PlaceCode = dr.Field<string>("PlaceCode"),
                PlaceNameVi = dr.Field<string>("PlaceNameVi"),
                PlaceNameTw = dr.Field<string>("PlaceNameTw"),
            });
        }


        protected IEnumerable<BodyUserCustomer> FormatSQLUserCustomer(int skip = 0, int pageSize = 50, string search = "", string place = "")
        {
            string sql = @"
                SELECT 
                    u.UserName,
                    u.CardNo,
                    u.CardChanged,
                    u.FullName,
                    u.FullNameVi,
                    u.DepartmentCode,
                    u.DepartmentName,
                    u.CompanyCode,
                    c.PlaceCode,
                    c.PlaceCodeDefault,
                    c.PhoneCompany,
                    c.PhoneMobile,
                    c.JoinDate,
                    c.ActiveDate,
                    c.Status
                FROM 
                    Users u
                LEFT JOIN 
                    Customers c ON u.UserName = c.UserName ";
            sql += (!string.IsNullOrWhiteSpace(search)) ? @"WHERE 
                    (u.UserName LIKE '%' + @search + '%')
                    AND (u.UserName LIKE 'VNW%' OR u.UserName LIKE 'C%') "
                : @"WHERE (u.UserName LIKE 'VNW%' OR u.UserName LIKE 'C%')
                    AND (c.JoinDate IS NOT NULL) ";
            sql += @"ORDER BY 
                    c.JoinDate DESC, -- Sắp xếp theo JoinDate, giá trị không NULL lên trước
                    u.UserName -- Sắp xếp theo UserName nếu JoinDate giống nhau
                OFFSET @skip ROWS FETCH NEXT @pageSize ROWS ONLY;";

            var dt = new DataTable();
            using (SqlConnection connection = new SqlConnection(connectionString))
            {
                SqlCommand command = new SqlCommand(sql, connection);
                command.Parameters.AddWithValue("@search", search ?? (object)DBNull.Value);
                command.Parameters.AddWithValue("@skip", skip);
                command.Parameters.AddWithValue("@pageSize", pageSize);

                connection.Open();

                using (SqlDataReader reader = command.ExecuteReader())
                {
                    dt.Load(reader);
                }
            }

            return dt.Rows.OfType<DataRow>().Select(dr => new BodyUserCustomer
            {
                UserName = dr.Field<string>("UserName"),
                CardNo = dr.Field<string>("CardNo"),
                CardChanged = dr.Field<int?>("CardChanged"),
                FullName = dr.Field<string>("FullName"),
                FullNameVi = dr.Field<string>("FullNameVi"),
                DepartmentCode = dr.Field<string>("DepartmentCode"),
                DepartmentName = dr.Field<string>("DepartmentName"),
                CompanyCode = dr.Field<string>("CompanyCode"),
                PlaceCode = dr.Field<string>("PlaceCode"),
                PlaceCodeDefault = dr.Field<string>("PlaceCodeDefault"),
                PhoneCompany = dr.Field<string>("PhoneCompany"),
                PhoneMobile = dr.Field<string>("PhoneMobile"),
                JoinDate = dr.Field<DateTime?>("JoinDate"),
                ActiveDate = dr.Field<DateTime?>("ActiveDate"),
                Status = dr.Field<byte?>("Status")
            });
        }

        protected IEnumerable<BodyYourUser> FormatSQLYourUser(int skip = 0, int pageSize = 50, string userName = "")
        {
            string sql = @"
                WITH SplitUsers AS (
                    -- Tách Directs và gắn nhãn 'Direct'
                    SELECT 
                        TRIM(value) AS UserName,
                        'Direct' AS Type
                    FROM 
                        YourUsers as Y
                    CROSS APPLY 
                        STRING_SPLIT(Directs, ';')
                    WHERE 
                        TRIM(value) <> '' 
                        AND Y.UserName = @userName
                    
                    UNION ALL
                    
                    -- Tách Chiefs và gắn nhãn 'Chief'
                    SELECT 
                        TRIM(value) AS UserName,
                        'Chief' AS Type
                    FROM 
                        YourUsers as Y
                    CROSS APPLY 
                        STRING_SPLIT(Chiefs, ';')
                    WHERE 
                        TRIM(value) <> '' 
                        AND Y.UserName = @userName
                )
                SELECT 
                    U.Id, U.UserName, U.FullName, U.FullNameVi, U.DepartmentCode, U.DepartmentName, U.CompanyCode, U.CardNo, U.CardChanged,
                    S.Type
                FROM 
                    SplitUsers S
                JOIN 
                    Users U 
                ON 
                    S.UserName = U.UserName
                ORDER BY U.Id
                OFFSET @skip ROWS FETCH NEXT @pageSize ROWS ONLY;";

            var dt = new DataTable();
            using (SqlConnection connection = new SqlConnection(connectionString))
            {
                SqlCommand command = new SqlCommand(sql, connection);
                command.Parameters.AddWithValue("@userName", string.IsNullOrEmpty(userName) ? (object)DBNull.Value : userName);
                command.Parameters.AddWithValue("@skip", skip);
                command.Parameters.AddWithValue("@pageSize", pageSize);

                connection.Open();

                using (SqlDataReader reader = command.ExecuteReader())
                {
                    dt.Load(reader);
                }
            }

            return dt.Rows.OfType<DataRow>().Select(dr => new BodyYourUser
            {
                UserName = dr.Field<string>("UserName"),
                Id = dr.Field<int>("Id"),
                FullName = dr.Field<string>("FullName"),
                FullNameVi = dr.Field<string>("FullNameVi"),
                DepartmentCode = dr.Field<string>("DepartmentCode"),
                DepartmentName = dr.Field<string>("DepartmentName"),
                CompanyCode = dr.Field<string>("CompanyCode"),
                CardNo = dr.Field<string>("CardNo"),
                CardChanged = dr.Field<int?>("CardChanged"),
                Type = dr.Field<string>("Type")
            });
        }

        protected IEnumerable<CemsFactoryYourUserBody> FormatSQLCemsFactoryUsers(int skip = 0, int pageSize = 50, string code = "")
        {
            string sql = @"
        WITH SplitUsers AS (
            -- Tách Directs và gắn nhãn 'Direct'
            SELECT 
                TRIM(value) AS UserName,
                'Direct' AS Type,
                CF.Code,
                CF.NameVi,
                CF.NameTw,
				CF.ParentCode
            FROM 
                CemsFactories as CF
            CROSS APPLY 
                STRING_SPLIT(Directs, ';')
            WHERE 
                TRIM(value) <> '' 
                AND (CF.Code = @code OR @code IS NULL)
            
            UNION ALL
            
            -- Tách Chiefs và gắn nhãn 'Chief'
            SELECT 
                TRIM(value) AS UserName,
                'Chief' AS Type,
                CF.Code,
                CF.NameVi,
                CF.NameTw,
				CF.ParentCode
            FROM 
                CemsFactories as CF
            CROSS APPLY 
                STRING_SPLIT(Chiefs, ';')
            WHERE 
                TRIM(value) <> '' 
                AND (CF.Code = @code OR @code IS NULL)
        )
        SELECT 
            U.Id, U.UserName, U.FullName, U.FullNameVi, U.DepartmentCode, U.DepartmentName, U.CompanyCode, U.CardNo, U.CardChanged,
            S.Code, S.NameVi, S.NameTw, S.Type, S.ParentCode
        FROM 
            SplitUsers S
        JOIN 
            Users U 
        ON 
            S.UserName = U.UserName
        ORDER BY U.Id
        OFFSET @skip ROWS FETCH NEXT @pageSize ROWS ONLY;";

            var dt = new DataTable();
            using (SqlConnection connection = new SqlConnection(connectionString))
            {
                SqlCommand command = new SqlCommand(sql, connection);
                command.Parameters.AddWithValue("@code", string.IsNullOrEmpty(code) ? (object)DBNull.Value : code);
                command.Parameters.AddWithValue("@skip", skip);
                command.Parameters.AddWithValue("@pageSize", pageSize);

                connection.Open();

                using (SqlDataReader reader = command.ExecuteReader())
                {
                    dt.Load(reader);
                }
            }

            return dt.Rows.OfType<DataRow>().Select(dr => new CemsFactoryYourUserBody
            {
                UserName = dr.Field<string>("UserName"),
                Id = dr.Field<int>("Id"),
                FullName = dr.Field<string>("FullName"),
                FullNameVi = dr.Field<string>("FullNameVi"),
                DepartmentCode = dr.Field<string>("DepartmentCode"),
                DepartmentName = dr.Field<string>("DepartmentName"),
                CompanyCode = dr.Field<string>("CompanyCode"),
                CardNo = dr.Field<string>("CardNo"),
                CardChanged = dr.Field<int?>("CardChanged"),
                Type = dr.Field<string>("Type"), // Direct hoặc Chief
                Code = dr.Field<string>("Code"), // Code của CemsFactory
                NameVi = dr.Field<string>("NameVi"), // Tên tiếng Việt của CemsFactory
                NameTw = dr.Field<string>("NameTw"),  // Tên tiếng Trung của CemsFactory
                ParentCode = dr.Field<string>("ParentCode")
            });
        }


        protected DataTable FormatCovid2SQL(string sql)
        {
            var data = new DataTable();
            using (SqlConnection connection = new SqlConnection(connectionString))
            {
                SqlCommand command = new SqlCommand(sql, connection);
                //command.Parameters.AddWithValue("@tPatSName", "Your-Parm-Value");
                connection.Open();
                try
                {
                    using (SqlDataReader reader = command.ExecuteReader())
                    {
                        data.Load(reader);
                        connection.Close();
                    }
                }
                finally
                {
                    // Always call Close when done reading.
                    connection.Close();
                }
            }
            return data;
        }

        protected DataTable FormatQuerySQL(string sql)
        {
            var data = new DataTable();
            using (SqlConnection connection = new SqlConnection(connectionString))
            {
                SqlCommand command = new SqlCommand(sql, connection);
                //command.Parameters.AddWithValue("@tPatSName", "Your-Parm-Value");
                connection.Open();
                try
                {
                    using (SqlDataReader reader = command.ExecuteReader())
                    {
                        data.Load(reader);
                        connection.Close();
                    }
                }
                finally
                {
                    // Always call Close when done reading.
                    connection.Close();
                }
            }
            return data;
        }

        protected IEnumerable<FoodOrderPdfBody> FormatFoodOrderNhaAnSQL(string myDate, int mealType, int status, string supplierCode = "")
        {
            string sql = @"
                SELECT  
                fo.Code,
                COALESCE(u.UserName, fo.UserName) AS UserName,
                fo.OrderDate,
                fo.MealType,
                fo.ActionType,
                fo.Total,
                fo.DiningTime,
                fo.FullName AS FullNameTw,
                COALESCE(u.FullNameVi, fo.FullName) AS FullName,
                fo.[Status],
                fo.SupplierCode,
                c.PhoneCompany,
                c.PhoneMobile,
                
                -- Gộp các giá trị của FoodOrderDetails thành chuỗi cách nhau bởi dấu chấm phẩy
                STRING_AGG(CAST(fod.FoodId AS VARCHAR), ';') AS FoodIds,
                STRING_AGG(CAST(fod.OrderCode AS VARCHAR), ';') AS OrderCodes,
                STRING_AGG(CAST(fod.Quantity AS VARCHAR), ';') AS Quantities,
                STRING_AGG(fod.Unit, ';') AS Units,
                STRING_AGG(CAST(fod.Price AS VARCHAR), ';') AS Prices,

                -- Thông tin món ăn và địa điểm
                STRING_AGG(f.NameVi, ';') AS FoodNamesVi,
                STRING_AGG(f.NameTw, ';') AS FoodNamesTw,
                STRING_AGG(CAST(f.Price AS VARCHAR), ';') AS FoodPrices,
                p.Code AS PlaceCode,
                p.NameVi AS PlaceNameVi,
                p.NameTw AS PlaceNameTw

            FROM 
                FoodOrders fo
            LEFT JOIN 
                Users u ON u.UserName = fo.UserName
            LEFT JOIN 
                Customers c ON c.UserName = fo.UserName
            LEFT JOIN 
                FoodOrderDetails fod ON fod.OrderCode = fo.Code
            LEFT JOIN 
                Foods f ON f.Id = fod.FoodId
            LEFT JOIN 
                Places p ON p.Code = fo.PlaceCode
                WHERE
                    CONVERT(date, fo.OrderDate) = @myDate AND fo.MealType = @mealType AND fo.[Status] = @status";
            sql += (string.IsNullOrWhiteSpace(supplierCode) || supplierCode == "EE") ? " AND (fo.SupplierCode is NULL or fo.SupplierCode ='EE')"
            : " AND fo.SupplierCode = @supplierCode";
            sql += @" GROUP BY
                    fo.Code,
                    fo.UserName,
                    fo.OrderDate,
                    fo.MealType,
                    fo.ActionType,
                    fo.Total,
                    fo.DiningTime,
                    fo.FullName,
                    fo.[Status],
                    fo.SupplierCode,
                    u.UserName,
                    u.FullNameVi,
                    c.PhoneCompany,
                    c.PhoneMobile,
                    p.Code,
                    p.NameVi,
                    p.NameTw";

            var dt = new DataTable();
            using (SqlConnection connection = new SqlConnection(connectionString))
            {
                SqlCommand command = new SqlCommand(sql, connection);
                command.Parameters.AddWithValue("@myDate", myDate);
                command.Parameters.AddWithValue("@mealType", mealType);
                command.Parameters.AddWithValue("@status", status);
                command.Parameters.AddWithValue("@supplierCode", supplierCode);
                connection.Open();

                SqlDataReader reader = command.ExecuteReader();
                try
                {
                    dt.Load(reader);
                    return dt.Rows.OfType<DataRow>().Select(dr => new FoodOrderPdfBody
                    {
                        OrderDate = dr.Field<DateTime>("OrderDate"),
                        MealType = mealType,
                        Code = dr.Field<string>("Code"),
                        UserName = dr.Field<string>("UserName"),
                        ActionType = dr.Field<byte>("ActionType"),
                        Total = dr.Field<decimal>("Total"),
                        DiningTime = dr.Field<string>("DiningTime"),
                        //
                        FullNameTw = dr.Field<string>("FullNameTw"),
                        FullName = dr.Field<string>("FullName"),
                        //
                        PhoneCompany = dr.Field<string>("PhoneCompany"),
                        PhoneMobile = dr.Field<string>("PhoneMobile"),
                        //
                        FoodIds = dr.Field<string>("FoodIds"),
                        OrderCodes = dr.Field<string>("OrderCodes"),
                        Quantities = dr.Field<string>("Quantities"),
                        Units = dr.Field<string>("Units"),
                        Prices = dr.Field<string>("Prices"),
                        //
                        FoodNamesVi = dr.Field<string>("FoodNamesVi"),
                        FoodNamesTw = dr.Field<string>("FoodNamesTw"),
                        FoodPrices = dr.Field<string>("FoodPrices"),
                        //
                        PlaceCode = dr.Field<string>("PlaceCode"),
                        PlaceNameVi = dr.Field<string>("PlaceNameVi"),
                        PlaceNameTw = dr.Field<string>("PlaceNameTw")
                    });
                }
                finally
                {
                    // Always call Close when done reading.
                    reader.Close();
                }
            }
        }
        //
        public IEnumerable<FoodOrderPdfBody> FormatFoodOrderNhaAnSQL2V2(string myDate, int mealType, int status, string supplierCode = "")
        {
            string sql = @"
                WITH Numbers AS (
                SELECT TOP (1000) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS Number
                FROM master.dbo.spt_values
            ),
            FilteredOrders AS (
                SELECT
                    fo.Code AS FoodOrderCode,
                    fo.UserName,
                    fo.OrderDate,
                    fo.MealType,
                    fo.ActionType,
                    fo.Total,
                    fo.DiningTime,
                    fo.FullName AS FullNameTw,
                    COALESCE(u.FullNameVi, fo.FullName) AS FullName,
                    fo.Status,
                    fo.SupplierCode,
                    c.PhoneCompany,
                    c.PhoneMobile,
                    p.Code AS PlaceCode,
                    p.NameVi AS PlaceNameVi,
                    p.NameTw AS PlaceNameTw
                FROM FoodOrders fo
                LEFT JOIN Users u ON u.UserName = fo.UserName
                LEFT JOIN Customers c ON c.UserName = fo.UserName
                LEFT JOIN Places p ON p.Code = fo.PlaceCode
                WHERE 
                    CONVERT(date, fo.OrderDate) = @myDate 
                    AND fo.MealType = @mealType 
                    AND fo.Status = @status
                    AND fo.SupplierCode = @supplierCode
            ),
            ExpandedDetails AS (
                SELECT  
                    fod.FoodId,
                    fod.OrderCode,
                    fod.Quantity,
                    fod.Unit,
                    fod.Price,
                    f.NameVi AS FoodNameVi,
                    f.NameTw AS FoodNameTw,
                    f.Price AS FoodPrice,
                    fo.*
                FROM FoodOrderDetails fod
                INNER JOIN FilteredOrders fo ON fo.FoodOrderCode = fod.OrderCode
                LEFT JOIN Foods f ON f.Id = fod.FoodId
            ),
            Final AS (
                SELECT 
                    ed.*,
                    n.Number
                FROM ExpandedDetails ed
                INNER JOIN Numbers n ON n.Number <= CAST(ed.Quantity AS INT)
            )
            SELECT 
                FoodOrderCode AS Code,
                UserName,
                OrderDate,
                MealType,
                ActionType,
                Total,
                DiningTime,
                FullNameTw,
                FullName,
                SupplierCode,
                PhoneCompany,
                PhoneMobile,
                OrderCode,
                1 AS Quantity,
                Unit,
                CAST(Price AS VARCHAR) AS Price,
                FoodNameVi,
                FoodNameTw,
                CAST(FoodPrice AS VARCHAR) AS FoodPrice,
                PlaceCode,
                PlaceNameVi,
                PlaceNameTw
            FROM Final
            ORDER BY FoodOrderCode, OrderCode, FoodId, Number;
            ";

            var dt = new DataTable();
            using (SqlConnection connection = new SqlConnection(connectionString))
            {
                SqlCommand command = new SqlCommand(sql, connection);
                command.Parameters.AddWithValue("@myDate", myDate);
                command.Parameters.AddWithValue("@mealType", mealType);
                command.Parameters.AddWithValue("@status", status);
                command.Parameters.AddWithValue("@supplierCode", supplierCode);
                connection.Open();

                SqlDataReader reader = command.ExecuteReader();
                try
                {
                    dt.Load(reader);
                    return dt.Rows.OfType<DataRow>().Select(dr => new FoodOrderPdfBody
                    {
                        Code = dr.Field<string>("Code"),
                        UserName = dr.Field<string>("UserName"),
                        OrderDate = dr.Field<DateTime>("OrderDate"),
                        MealType = mealType,
                        ActionType = dr.Field<byte>("ActionType"),
                        Total = Convert.ToDecimal(dr["Total"]),
                        DiningTime = dr.Field<string>("DiningTime"),
                        FullNameTw = dr.Field<string>("FullNameTw"),
                        FullName = dr.Field<string>("FullName"),
                        SupplierCode = dr.Field<string>("SupplierCode"),
                        PhoneCompany = dr.Field<string>("PhoneCompany"),
                        PhoneMobile = dr.Field<string>("PhoneMobile"),
                        OrderCodes = dr.Field<string>("OrderCode"),
                        Quantities = dr.Field<int>("Quantity").ToString("0"), // Quantity fixed to 1 for each record
                        Units = dr.Field<string>("Unit"),
                        Prices = dr.Field<string>("Price"),
                        FoodNamesVi = dr.Field<string>("FoodNameVi"),
                        FoodNamesTw = dr.Field<string>("FoodNameTw"),
                        FoodPrices = dr.Field<string>("FoodPrice"),
                        PlaceCode = dr.Field<string>("PlaceCode"),
                        PlaceNameVi = dr.Field<string>("PlaceNameVi"),
                        PlaceNameTw = dr.Field<string>("PlaceNameTw")
                    });
                }
                finally
                {
                    reader.Close();
                }
            }
        }



        public IEnumerable<FoodOrderPdfBody> FormatFoodOrderNhaAnSQL2(string myDate, int mealType, int status, string supplierCode = "")
        {
            string sql = @"
                    WITH FilteredDetails AS
                (
                    SELECT 
                        fod.FoodId,
                        fod.OrderCode,
                        fod.Quantity,
                        fod.Unit,
                        fod.Price,
                        f.NameVi AS FoodNameVi,
                        f.NameTw AS FoodNameTw,
                        f.Price AS FoodPrice,
                        fo.Code AS FoodOrderCode,
                        fo.UserName,
                        fo.OrderDate,
                        fo.MealType,
                        fo.ActionType,
                        fo.Total,
                        fo.DiningTime,
                        fo.FullName AS FullNameTw,
                        COALESCE(u.FullNameVi, fo.FullName) AS FullName,
                        fo.[Status],
                        fo.SupplierCode,
                        c.PhoneCompany,
                        c.PhoneMobile,
                        p.Code AS PlaceCode,
                        p.NameVi AS PlaceNameVi,
                        p.NameTw AS PlaceNameTw,
                        CAST(CEILING(fod.Quantity) AS INT) AS QuantityInt  -- làm tròn để xử lý nhân bản
                    FROM 
                        FoodOrderDetails fod
                    INNER JOIN FoodOrders fo ON fo.Code = fod.OrderCode
                    LEFT JOIN Users u ON u.UserName = fo.UserName
                    LEFT JOIN Customers c ON c.UserName = fo.UserName
                    LEFT JOIN Foods f ON f.Id = fod.FoodId
                    LEFT JOIN Places p ON p.Code = fo.PlaceCode
                    WHERE 
                        CONVERT(date, fo.OrderDate) = @myDate 
                        AND fo.MealType = @mealType 
                        AND fo.[Status] = @status
                        AND fo.SupplierCode = @supplierCode
                ),
                ExpandedDetails AS
                (
                    SELECT 
                        fd.FoodId,
                        fd.OrderCode,
                        fd.Quantity,
                        fd.Unit,
                        CAST(fd.Price AS VARCHAR) AS Price,
                        fd.FoodNameVi,
                        fd.FoodNameTw,
                        CAST(fd.FoodPrice AS VARCHAR) AS FoodPrice,
                        fd.FoodOrderCode,
                        fd.UserName,
                        fd.OrderDate,
                        fd.MealType,
                        fd.ActionType,
                        fd.Total,
                        fd.DiningTime,
                        fd.FullNameTw,
                        fd.FullName,
                        fd.Status,
                        fd.SupplierCode,
                        fd.PhoneCompany,
                        fd.PhoneMobile,
                        fd.PlaceCode,
                        fd.PlaceNameVi,
                        fd.PlaceNameTw
                    FROM 
                        FilteredDetails fd
                    CROSS APPLY (
                        SELECT TOP (fd.QuantityInt) 1 AS n
                        FROM master.dbo.spt_values
                    ) AS X
                )
                SELECT 
                    FoodOrderCode AS Code,
                    UserName,
                    OrderDate,
                    MealType,
                    ActionType,
                    Total,
                    DiningTime,
                    FullNameTw,
                    FullName,
                    SupplierCode,
                    PhoneCompany,
                    PhoneMobile,
                    OrderCode,
                    Quantity,
                    Unit,
                    Price,
                    FoodNameVi,
                    FoodNameTw,
                    FoodPrice,
                    PlaceCode,
                    PlaceNameVi,
                    PlaceNameTw
                FROM 
                    ExpandedDetails
                ORDER BY 
                    FoodOrderCode, OrderCode, FoodId;
        ";

            var dt = new DataTable();
            using (SqlConnection connection = new SqlConnection(connectionString))
            {
                SqlCommand command = new SqlCommand(sql, connection);
                command.Parameters.AddWithValue("@myDate", myDate);
                command.Parameters.AddWithValue("@mealType", mealType);
                command.Parameters.AddWithValue("@status", status);
                command.Parameters.AddWithValue("@supplierCode", supplierCode);
                connection.Open();

                SqlDataReader reader = command.ExecuteReader();
                try
                {
                    dt.Load(reader);
                    return dt.Rows.OfType<DataRow>().Select(dr => new FoodOrderPdfBody
                    {
                        Code = dr.Field<string>("Code"),
                        UserName = dr.Field<string>("UserName"),
                        OrderDate = dr.Field<DateTime>("OrderDate"),
                        MealType = mealType,
                        ActionType = dr.Field<byte>("ActionType"),
                        Total = dr.Field<decimal>("Total"),
                        DiningTime = dr.Field<string>("DiningTime"),
                        FullNameTw = dr.Field<string>("FullNameTw"),
                        FullName = dr.Field<string>("FullName"),
                        //Status = dr.Field<int>("Status").ToString(), // Chuyển int thành string
                        SupplierCode = dr.Field<string>("SupplierCode"),
                        PhoneCompany = dr.Field<string>("PhoneCompany"),
                        PhoneMobile = dr.Field<string>("PhoneMobile"),
                        //FoodIds = dr.Field<int>("FoodId").ToString(), // Chuyển FoodId (int) thành string
                        OrderCodes = dr.Field<string>("OrderCode"),
                        Quantities = dr.Field<decimal>("Quantity").ToString("0.##"), // Chuyển decimal thành string
                        Units = dr.Field<string>("Unit"),
                        Prices = dr.Field<string>("Price"), // Giá đã được CAST thành string trong SQL
                        FoodNamesVi = dr.Field<string>("FoodNameVi"),
                        FoodNamesTw = dr.Field<string>("FoodNameTw"),
                        FoodPrices = dr.Field<string>("FoodPrice"), // Giá thực phẩm đã được CAST thành string trong SQL
                        PlaceCode = dr.Field<string>("PlaceCode"),
                        PlaceNameVi = dr.Field<string>("PlaceNameVi"),
                        PlaceNameTw = dr.Field<string>("PlaceNameTw")
                    });
                }
                finally
                {
                    reader.Close();
                }
            }
        }

        public IEnumerable<FoodOrderPdfBody> FormatFoodOrderNhaAnSQL3(string myDate, int mealType, int status, string supplierCode = "")
        {
            string sql = @"
            WITH Numbers AS
            (
                -- Tạo bảng số từ 1 đến giá trị tối đa Quantity
                SELECT TOP 1500 ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS Number
                FROM sys.all_objects
            ),
            ExpandedDetails AS
            (
                SELECT  
                    fod.FoodId,
                    fod.OrderCode,
                    fod.Quantity,
                    fod.Unit,
                    CAST(fod.Price AS VARCHAR) AS Price,  -- CAST để chuyển Price thành VARCHAR
                    f.NameVi AS FoodNameVi,
                    f.NameTw AS FoodNameTw,
                    CAST(f.Price AS VARCHAR) AS FoodPrice,  -- CAST để chuyển FoodPrice thành VARCHAR
                    fo.Code AS FoodOrderCode,
                    fo.UserName,
                    fo.OrderDate,
                    fo.MealType,
                    fo.ActionType,
                    fo.Total,
                    fo.DiningTime,
                    fo.FullName AS FullNameTw,
                    COALESCE(u.FullNameVi, fo.FullName) AS FullName,
                    fo.[Status],
                    fo.SupplierCode,
                    c.PhoneCompany,
                    c.PhoneMobile,
                    p.Code AS PlaceCode,
                    p.NameVi AS PlaceNameVi,
                    p.NameTw AS PlaceNameTw
                FROM 
                    FoodOrderDetails fod
                INNER JOIN Numbers n ON n.Number <= fod.Quantity  -- Nhân bản các dòng theo Quantity
                LEFT JOIN FoodOrders fo ON fo.Code = fod.OrderCode
                LEFT JOIN Users u ON u.UserName = fo.UserName
                LEFT JOIN Customers c ON c.UserName = fo.UserName
                LEFT JOIN Foods f ON f.Id = fod.FoodId
                LEFT JOIN Places p ON p.Code = fo.PlaceCode
                WHERE 
                    CONVERT(date, fo.OrderDate) = @myDate 
                    AND fo.MealType = @mealType 
                    AND fo.[Status] = @status
                    AND fo.SupplierCode = @supplierCode
                    -- AND ((fo.SupplierCode IS NULL OR fo.SupplierCode = 'EE') OR fo.SupplierCode = @supplierCode)
            )
            SELECT 
                FoodOrderCode AS Code,
                UserName,
                OrderDate,
                MealType,
                ActionType,
                Total,
                DiningTime,
                FullNameTw,
                FullName,
                SupplierCode,
                PhoneCompany,
                PhoneMobile,
                OrderCode,
                Quantity,
                Unit,
                Price,
                FoodNameVi,
                FoodNameTw,
                FoodPrice,
                PlaceCode,
                PlaceNameVi,
                PlaceNameTw
            FROM 
                ExpandedDetails
            ORDER BY 
                FoodOrderCode, OrderCode, FoodId;
        ";

            var dt = new DataTable();
            using (SqlConnection connection = new SqlConnection(connectionString))
            {
                SqlCommand command = new SqlCommand(sql, connection);
                command.Parameters.AddWithValue("@myDate", myDate);
                command.Parameters.AddWithValue("@mealType", mealType);
                command.Parameters.AddWithValue("@status", status);
                command.Parameters.AddWithValue("@supplierCode", supplierCode);
                connection.Open();

                SqlDataReader reader = command.ExecuteReader();
                try
                {
                    dt.Load(reader);
                    return dt.Rows.OfType<DataRow>().Select(dr => new FoodOrderPdfBody
                    {
                        Code = dr.Field<string>("Code"),
                        UserName = dr.Field<string>("UserName"),
                        OrderDate = dr.Field<DateTime>("OrderDate"),
                        MealType = mealType,
                        ActionType = dr.Field<byte>("ActionType"),
                        Total = dr.Field<decimal>("Total"),
                        DiningTime = dr.Field<string>("DiningTime"),
                        FullNameTw = dr.Field<string>("FullNameTw"),
                        FullName = dr.Field<string>("FullName"),
                        //Status = dr.Field<int>("Status").ToString(), // Chuyển int thành string
                        SupplierCode = dr.Field<string>("SupplierCode"),
                        PhoneCompany = dr.Field<string>("PhoneCompany"),
                        PhoneMobile = dr.Field<string>("PhoneMobile"),
                        //FoodIds = dr.Field<int>("FoodId").ToString(), // Chuyển FoodId (int) thành string
                        OrderCodes = dr.Field<string>("OrderCode"),
                        Quantities = dr.Field<decimal>("Quantity").ToString("0.##"), // Chuyển decimal thành string
                        Units = dr.Field<string>("Unit"),
                        Prices = dr.Field<string>("Price"), // Giá đã được CAST thành string trong SQL
                        FoodNamesVi = dr.Field<string>("FoodNameVi"),
                        FoodNamesTw = dr.Field<string>("FoodNameTw"),
                        FoodPrices = dr.Field<string>("FoodPrice"), // Giá thực phẩm đã được CAST thành string trong SQL
                        PlaceCode = dr.Field<string>("PlaceCode"),
                        PlaceNameVi = dr.Field<string>("PlaceNameVi"),
                        PlaceNameTw = dr.Field<string>("PlaceNameTw")
                    });
                }
                finally
                {
                    reader.Close();
                }
            }
        }

        public IEnumerable<FoodOrderReportSumFHSBody> FormatFoodOrderReportSumFHS(string from, string to, int mealType = 2, string supplierCode = "NA")
        {
            string sql = @"
            SELECT CONVERT(date, fo.OrderDate) as OrderDate, fo.MealType, SUM(fd.Quantity) as Quantity, SUM(fo.total) as TotalMoney FROM FoodOrders as fo
            INNER JOIN FoodOrderDetails as fd ON fo.Code = fd.OrderCode
            WHERE @from <= CONVERT(date,fo.OrderDate) and CONVERT(date,fo.OrderDate) <= @to
            AND fo.SupplierCode = @supplierCode AND fo.MealType = @mealType
            GROUP BY CONVERT(date, fo.OrderDate), fo.MealType
            ORDER BY CONVERT(date, fo.OrderDate);";

            if (supplierCode == "EE")
            {
                sql = @"
            SELECT CONVERT(date, fo.OrderDate) as OrderDate, fo.MealType, 
            --SUM(fd.Quantity) as Quantity, 
            SUM(CASE 
            WHEN fd.OrderCode IS NOT NULL THEN fd.Quantity  -- Nếu có chi tiết đơn hàng, lấy tổng số lượng
            ELSE 1  -- Nếu không có, mặc định là 1
            END) AS Quantity,
            SUM(fo.total) as TotalMoney FROM FoodOrders as fo
            LEFT JOIN FoodOrderDetails as fd ON fo.Code = fd.OrderCode
            WHERE @from <= CONVERT(date,fo.OrderDate) and CONVERT(date,fo.OrderDate) <= @to
            AND (fo.SupplierCode = @supplierCode OR fo.SupplierCode is NULL) AND fo.MealType = @mealType
            GROUP BY CONVERT(date, fo.OrderDate), fo.MealType
            ORDER BY CONVERT(date, fo.OrderDate);";
            }

            var dt = new DataTable();
            using (SqlConnection connection = new SqlConnection(connectionString))
            {
                SqlCommand command = new SqlCommand(sql, connection);
                command.Parameters.AddWithValue("@from", from);
                command.Parameters.AddWithValue("@to", to);
                command.Parameters.AddWithValue("@mealType", mealType);
                command.Parameters.AddWithValue("@supplierCode", supplierCode);
                connection.Open();

                SqlDataReader reader = command.ExecuteReader();
                try
                {
                    dt.Load(reader);
                    return dt.Rows.OfType<DataRow>().Select(dr => new FoodOrderReportSumFHSBody
                    {
                        OrderDate = dr.Field<DateTime>("OrderDate"),
                        MealType = dr.Field<byte>("MealType"),
                        Quantity = dr.Field<decimal>("Quantity"),
                        TotalMoney = dr.Field<decimal>("TotalMoney")
                    });
                }
                finally
                {
                    reader.Close();
                }
            }
        }

        public IEnumerable<FoodOrderTemByPlace> FormatFoodTemByPlace(string myDate, string supplierCode = "NA")
        {
            string sql = @"
            WITH AggregatedData AS (
                SELECT 
                    fo.PlaceCode,
                    p.NameVi AS PlaceNameVi,
                    p.NameTw AS PlaceNameTw,
                    fod.FoodId,
                    f.NameVi AS FoodNameVi,
                    f.NameTw AS FoodNameTw,
                    SUM(fod.Quantity) AS TotalQuantity
                FROM 
                    FoodOrders fo
                INNER JOIN 
                    FoodOrderDetails fod ON fo.Code = fod.OrderCode
                INNER JOIN 
                    Foods f ON f.Id = fod.FoodId
                INNER JOIN 
                    Places p ON fo.PlaceCode = p.Code
                WHERE 
                    CONVERT(date, fo.OrderDate) = @myDate AND fo.SupplierCode = @supplierCode
                GROUP BY 
                    fo.PlaceCode, p.NameVi, p.NameTw, fod.FoodId, f.NameVi, f.NameTw
            )
            SELECT 
                PlaceCode,
                PlaceNameVi,
                PlaceNameTw,
                STRING_AGG(CAST(FoodId AS VARCHAR) + ': ' + CAST(CAST(TotalQuantity AS INT) AS VARCHAR), ';') AS FoodAndQuantity,
                STRING_AGG(FoodNameVi + ': ' + CAST(CAST(TotalQuantity AS INT) AS VARCHAR), ';') AS FoodViAndQuantity,
                STRING_AGG(FoodNameTw + ': ' + CAST(CAST(TotalQuantity AS INT) AS VARCHAR), ';') AS FoodTwAndQuantity
            FROM 
                AggregatedData
            GROUP BY 
                PlaceCode, PlaceNameVi, PlaceNameTw
            ORDER BY 
                PlaceCode;";

            var dt = new DataTable();
            using (SqlConnection connection = new SqlConnection(connectionString))
            {
                SqlCommand command = new SqlCommand(sql, connection);
                command.Parameters.AddWithValue("@myDate", myDate);
                command.Parameters.AddWithValue("@supplierCode", supplierCode);
                connection.Open();

                SqlDataReader reader = command.ExecuteReader();
                try
                {
                    dt.Load(reader);
                    return dt.Rows.OfType<DataRow>().Select(dr => new FoodOrderTemByPlace
                    {
                        PlaceCode = dr.Field<string>("PlaceCode"),
                        PlaceNameVi = dr.Field<string>("PlaceNameVi"),
                        PlaceNameTw = dr.Field<string>("PlaceNameTw"),
                        FoodAndQuantity = dr.Field<string>("FoodAndQuantity"),
                        FoodViAndQuantity = dr.Field<string>("FoodViAndQuantity"),
                        FoodTwAndQuantity = dr.Field<string>("FoodTwAndQuantity"),
                    });
                }
                finally
                {
                    reader.Close();
                }
            }
        }

        public IEnumerable<TopFoodOfOrderDateBody> FormatTopFoodOfOrderDate(string from, string to, int mealType = 2, string supplierCode = "NA")
        {
            string sql = @"
                SELECT F.Id, F.NameVi, F.NameTw, F.Unit, F.Price,
                    SUM(FOD.Quantity) AS TotalQuantity,
                    SUM(FOD.Quantity * FOD.Price) AS TotalAmount
                FROM Foods F
                JOIN FoodOrderDetails FOD ON F.Id = FOD.FoodId
                JOIN FoodOrders FO ON FO.Code = FOD.OrderCode
                WHERE FO.SupplierCode = @supplierCode
                    AND CONVERT(date,FO.OrderDate) BETWEEN @from AND @to
                    AND (FO.Status=2 OR FO.Status=6)
                GROUP BY 
                    F.Id,F.NameVi, F.NameTw, F.Unit, F.Price
                ORDER BY 
                    TotalQuantity DESC;";

            if (supplierCode == "EE")
            {
                sql = @"
                SELECT F.Id, F.NameVi, F.NameTw, F.Unit, F.Price,
                    SUM(FOD.Quantity) AS TotalQuantity,
                    SUM(FOD.Quantity * FOD.Price) AS TotalAmount
                FROM Foods F
                JOIN FoodOrderDetails FOD ON F.Id = FOD.FoodId
                JOIN FoodOrders FO ON FO.Code = FOD.OrderCode
                WHERE (FO.SupplierCode = @supplierCode OR FO.SupplierCode is NULL)
                    AND CONVERT(date,FO.OrderDate) BETWEEN @from AND @to
                    AND (FO.Status=2 OR FO.Status=6)
                GROUP BY 
                    F.Id,F.NameVi, F.NameTw, F.Unit, F.Price
                ORDER BY 
                    TotalQuantity DESC;";
            }

            var dt = new DataTable();
            using (SqlConnection connection = new SqlConnection(connectionString))
            {
                SqlCommand command = new SqlCommand(sql, connection);
                command.Parameters.AddWithValue("@from", from);
                command.Parameters.AddWithValue("@to", to);
                command.Parameters.AddWithValue("@supplierCode", supplierCode);
                connection.Open();

                SqlDataReader reader = command.ExecuteReader();
                try
                {
                    dt.Load(reader);
                    return dt.Rows.OfType<DataRow>().Select(dr => new TopFoodOfOrderDateBody
                    {
                        NameVi = dr.Field<string>("NameVi"),
                        NameTw = dr.Field<string>("NameTw"),
                        Price = dr.Field<decimal>("Price"),
                        TotalQuantity = dr.Field<decimal>("TotalQuantity"),
                        TotalAmount = dr.Field<decimal>("TotalAmount")
                    });
                }
                finally
                {
                    reader.Close();
                }
            }
        }


        protected IEnumerable<FoodOrderListMobile> FormatFoodOrderListMobile(
      int skip = 0, int pageSize = 50, string orderDate = "",
      int? mealType = null, string search = "", string supplierCode = "NA")
        {
            string sql = @"
                WITH OrderedFoodOrders AS (
                SELECT 
                    fo.Code, 
                    fo.UserName, 
                    ISNULL(u.FullNameVi, '') AS FullNameVi,
                    fo.FullName, 
                    fo.DepartCode, 
                    fo.OrderDate, 
                    fo.CreateDate, 
                    fo.MealType, 
                    fo.ActionType, 
                    fo.Total AS TotalMoney, 
                    fo.Status, 
                    fo.PlaceCode, 
                    fo.SupplierCode, 
                    fo.DiningTime, 
                    fo.TableCode,
                    ISNULL(NameVis, '') AS NameVis,
                    ISNULL(NameTws, '') AS NameTws,
                    ISNULL(CountDetail, 0) AS CountDetail,
                    ISNULL(DetailProductVi, '') AS DetailProductVi,
                    ISNULL(DetailProductTw, '') AS DetailProductTw
                FROM FoodOrders fo
                LEFT JOIN Users u ON fo.UserName = u.UserName
                OUTER APPLY (
                    SELECT 
                        -- Tổng số lượng món ăn
                        SUM(fod.Quantity) AS CountDetail,

                        -- Danh sách món ăn tiếng Việt
                        STRING_AGG(
                            CASE 
                                WHEN fod.Quantity > 1 
                                THEN CONCAT(CAST(fod.Quantity AS INT), ' x ', f.NameVi)  
                                ELSE f.NameVi
                            END, 
                            ', '
                        ) AS NameVis,

                        -- Danh sách món ăn tiếng Trung
                        STRING_AGG(
                            CONCAT(f.NameTw, ' (', fod.Price, ' x ', CAST(fod.Quantity AS INT), ')'),
                            ', '
                        ) AS NameTws,

                        -- Chi tiết sản phẩm (Việt)
                        STRING_AGG(
                            CONCAT(f.NameVi, ' x ', CAST(fod.Quantity AS INT), ' = ', CAST(fod.Quantity * fod.Price AS INT)), 
                            ', '
                        ) AS DetailProductVi,

                        -- Chi tiết sản phẩm (Trung)
                        STRING_AGG(
                            CONCAT(f.NameTw, ' x ', CAST(fod.Quantity AS INT), ' = ', CAST(fod.Quantity * fod.Price AS INT)), 
                            ', '
                        ) AS DetailProductTw
                    FROM FoodOrderDetails fod
                    LEFT JOIN Foods f ON fod.FoodId = f.Id
                    WHERE fod.OrderCode = fo.Code
                ) AS OrderDetails
                WHERE (@orderDate IS NULL OR CAST(fo.OrderDate AS DATE) = @orderDate)
                AND (@search IS NULL OR @search = '' 
                    OR fo.UserName LIKE '%' + COALESCE(@search, '') + '%'
                    OR fo.Code LIKE '%' + COALESCE(@search, '') + '%')
                AND (@mealType IS NULL OR fo.MealType = @mealType)
                AND (@supplierCode IS NULL OR fo.SupplierCode = @supplierCode)
            )
            SELECT * 
            FROM OrderedFoodOrders
            ORDER BY OrderDate
            OFFSET @skip ROWS FETCH NEXT @pageSize ROWS ONLY;

    ";

            var dt = new DataTable();
            using (SqlConnection connection = new SqlConnection(connectionString))
            {
                SqlCommand command = new SqlCommand(sql, connection);
                command.Parameters.AddWithValue("@skip", skip);
                command.Parameters.AddWithValue("@pageSize", pageSize);
                command.Parameters.AddWithValue("@orderDate", string.IsNullOrEmpty(orderDate) ? (object)DBNull.Value : orderDate);
                command.Parameters.AddWithValue("@search", string.IsNullOrEmpty(search) ? (object)DBNull.Value : search);
                command.Parameters.AddWithValue("@mealType", mealType.HasValue ? (object)mealType.Value : DBNull.Value);
                command.Parameters.AddWithValue("@supplierCode", string.IsNullOrEmpty(supplierCode) ? (object)DBNull.Value : supplierCode);

                connection.Open();
                SqlDataReader reader = command.ExecuteReader();

                try
                {
                    dt.Load(reader);
                    return dt.Rows.OfType<DataRow>().Select(dr => new FoodOrderListMobile
                    {
                        Code = dr.Field<string>("Code") ?? "",
                        UserName = dr.Field<string>("UserName") ?? "",
                        FullNameVi = dr.Field<string>("FullNameVi") ?? "",
                        FullName = dr.Field<string>("FullName") ?? "",
                        DepartCode = dr.Field<string>("DepartCode") ?? "",
                        OrderDate = dr.Field<DateTime>("OrderDate"),
                        CreateDate = dr.IsNull("CreateDate") ? (DateTime?)null : dr.Field<DateTime>("CreateDate"),
                        MealType = dr.Field<byte>("MealType"),
                        ActionType = dr.Field<byte>("ActionType"),
                        TotalMoney = dr.Field<decimal>("TotalMoney"),
                        Status = dr.Field<byte>("Status"),
                        PlaceCode = dr.Field<string>("PlaceCode") ?? "",
                        SupplierCode = dr.Field<string>("SupplierCode") ?? "",
                        DiningTime = dr.Field<string>("DiningTime") ?? "",
                        TableCode = dr.Field<string>("TableCode") ?? "",
                        NameVis = dr.Field<string>("NameVis") ?? "",
                        NameTws = dr.Field<string>("NameTws") ?? "",
                        CountDetail = dr.Field<decimal?>("CountDetail") ?? 0,
                        DetailProductVi = dr.Field<string>("DetailProductVi") ?? "",
                        DetailProductTw = dr.Field<string>("DetailProductTw") ?? ""
                    });
                }
                finally
                {
                    reader.Close();
                }
            }

            //     string sqlTemp = @"
            //     WITH OrderedFoodOrders AS (
            //     SELECT 
            //         fo.Code, 
            //         fo.UserName, 
            //         ISNULL(u.FullNameVi, '') AS FullNameVi,
            //         fo.FullName, 
            //         fo.DepartCode, 
            //         fo.OrderDate, 
            //         fo.CreateDate, 
            //         fo.MealType, 
            //         fo.ActionType, 
            //         fo.Total AS TotalMoney, 
            //         fo.Status, 
            //         fo.PlaceCode, 
            //         fo.SupplierCode, 
            //         fo.DiningTime, 
            //         fo.TableCode,
            //         ISNULL(NameVis, '') AS NameVis,
            //         ISNULL(NameTws, '') AS NameTws
            //     FROM FoodOrders fo
            //     LEFT JOIN Users u ON fo.UserName = u.UserName
            //     OUTER APPLY (
            //         SELECT 
            //             STRING_AGG(
            //                 CASE 
            //                     WHEN fod.Quantity > 1 
            //                     THEN CONCAT(CAST(fod.Quantity AS INT), ' x ', f.NameVi)  
            //                     ELSE f.NameVi
            //                 END, 
            //                 ', '
            //             ) AS NameVis,
            //             STRING_AGG(
            //                 CONCAT(f.NameTw, ' (', fod.Price, ' x ', CAST(fod.Quantity AS INT), ')'),
            //                 ', '
            //             ) AS NameTws
            //         FROM FoodOrderDetails fod
            //         LEFT JOIN Foods f ON fod.FoodId = f.Id
            //         WHERE fod.OrderCode = fo.Code
            //     ) AS OrderDetails
            //     WHERE (@orderDate IS NULL OR CAST(fo.OrderDate AS DATE) = @orderDate)
            //     AND (@search IS NULL OR @search = '' 
            //         OR fo.UserName LIKE '%' + COALESCE(@search, '') + '%'
            //         OR fo.Code LIKE '%' + COALESCE(@search, '') + '%')
            //     AND (@mealType IS NULL OR fo.MealType = @mealType)
            //     AND (@supplierCode IS NULL OR fo.SupplierCode = @supplierCode)
            // )
            // SELECT * 
            // FROM OrderedFoodOrders
            // ORDER BY OrderDate
            // OFFSET @skip ROWS FETCH NEXT @pageSize ROWS ONLY;";
        }


    }
}