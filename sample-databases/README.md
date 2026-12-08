# Sample databases

This folder contains a reproducible college-data seed script. Run it from the repository root:

```powershell
dotnet run --project src\UrsDBEngine -- --file sample-databases\college-demo.sql
```

It creates a `college` database in the default `data\` directory. Generated database files are ignored by Git. The ordered learning lessons are in [`examples/`](../examples/).
