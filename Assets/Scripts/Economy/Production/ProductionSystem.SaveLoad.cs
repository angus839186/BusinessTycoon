using UnityEngine;

public sealed partial class ProductionSystem
{
    private bool isRestoringState;

    public void PrepareForLoad()
    {
        isRestoringState = true;

        foreach (BuildingInstance building in buildings)
        {
            if (building != null)
                Destroy(building.gameObject);
        }

        buildings.Clear();
        locationEvaluations.Clear();
        globalInventory.Clear();
        incomeRecords.Clear();
        expenseRecords.Clear();
        monthlyFinanceRecords.Clear();
    }

    public void RestoreGlobalResource(
        ResourceDefinition resource,
        int amount
    )
    {
        if (resource == null || amount <= 0)
            return;

        globalInventory.Add(resource, amount);
    }

    public void RestoreIncomeRecord(IncomeRecord record)
    {
        if (record == null)
            return;

        incomeRecords.Add(record);

        TrimRecords(incomeRecords, maxIncomeRecords);
    }

    public void RestoreExpenseRecord(ExpenseRecord record)
    {
        if (record == null)
            return;

        expenseRecords.Add(record);

        TrimRecords(expenseRecords, maxExpenseRecords);
    }
    public void RestoreMonthlyFinanceRecord(
    int month,
    int income,
    int expense
)
    {
        if (month <= 0)
            return;

        foreach (
            MonthlyFinanceRecord existingRecord
            in monthlyFinanceRecords
        )
        {
            if (existingRecord.month == month)
                return;
        }

        MonthlyFinanceRecord record =
            new MonthlyFinanceRecord(month);

        record.AddIncome(income);
        record.AddExpense(expense);

        monthlyFinanceRecords.Add(record);
    }

    public void CompleteLoad()
    {
        GetOrCreateMonthlyFinanceRecord();
        isRestoringState = false;

        BuildingsChanged?.Invoke();
        FinanceChanged?.Invoke();
        DataChanged?.Invoke();
    }
}