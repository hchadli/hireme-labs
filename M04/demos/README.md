# HireMe demo

Sample project for the course chapter "Code collaboration". The four deployments (dev, tst, acc, prd) are simulated: the pipeline prints what it would do.

- `azure-pipelines.yml`: the pipeline for Azure DevOps
- `.github/workflows/hireme.yml`: the same pipeline for GitHub
- `libs/`: two small packages, published by `pipelines/package.yml`
