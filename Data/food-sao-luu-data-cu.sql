
--//B1: Ch?y ?o?n này tr??c
-- Sao l?u d? li?u logs t??ng ?ng ??n hàng c?
SELECT L.*
INTO FoodLogs_Backup_20250503
FROM FoodLogs L
JOIN FoodOrders O ON L.FoodOrderCode = O.Code
WHERE O.OrderDate < DATEADD(MONTH, -3, GETDATE());

-- Sau ?ó xóa
DELETE L
FROM FoodLogs L
JOIN FoodOrders O ON L.FoodOrderCode = O.Code
WHERE O.OrderDate < DATEADD(MONTH, -3, GETDATE());


--//B2: Ch?y ?o?n này 
BEGIN TRANSACTION;

BEGIN TRY
    -- B??c 1: Sao l?u
    SELECT * INTO FoodOrders_Backup_20250503
    FROM FoodOrders
    WHERE OrderDate < DATEADD(MONTH, -3, GETDATE());

    SELECT D.*
    INTO FoodOrderDetails_Backup_20250503
    FROM FoodOrderDetails D
    JOIN FoodOrders O ON D.OrderCode = O.Code
    WHERE O.OrderDate < DATEADD(MONTH, -3, GETDATE());

    -- B??c 2: Xóa
    DELETE D
    FROM FoodOrderDetails D
    JOIN FoodOrders O ON D.OrderCode = O.Code
    WHERE O.OrderDate < DATEADD(MONTH, -3, GETDATE());

    DELETE FROM FoodOrders
    WHERE OrderDate < DATEADD(MONTH, -3, GETDATE());

    COMMIT;
    PRINT 'Xóa và sao l?u thành công!';
END TRY
BEGIN CATCH
    ROLLBACK;
    PRINT 'L?i x?y ra. ?ã rollback.';
    THROW;
END CATCH;
