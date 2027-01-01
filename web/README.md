# TeamFlow web app

React and TypeScript, built with Vite. It talks to the API in `../src/TeamFlow.Api`.

1. Start the API from the repository root: `dotnet run --project src/TeamFlow.Api`
2. In this folder: `npm install`, then `npm run dev`
3. Open http://localhost:5173 and sign in with a seeded user. The password is `Seed:Password` in
   `src/TeamFlow.Api/appsettings.Development.json`.

| Command | What it does |
|---|---|
| `npm test` | Runs the tests. They use a fake API, so the real one does not have to run. |
| `npm run build` | Checks the types and builds into `dist/`. Set `VITE_API_URL` to the address of the API. |
| `npm run lint` | Checks the code for common mistakes. |
| `npm run generate-api` | Updates `src/api/schema.d.ts` after a change in the API. The API must be running. |
