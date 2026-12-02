# CI execution evidence

## Verified successful workflow runs
- Main branch push: https://github.com/0388580298co-dot/asm-m-nnl/actions/runs/46977300855
  - Checkout, .NET setup, Chrome setup, restore, build, test and artifact upload all completed successfully.
- Pull request #1: https://github.com/0388580298co-dot/asm-m-nnl/actions/runs/46977237702
  - Checkout, .NET setup, Chrome setup, restore, build, test and artifact upload all completed successfully.
- Pull request #1 was merged; merge commit: e0454ca4fc216273ac01c3e322601cfec9067fd6.

## Three-run stability check
The workflow now runs the full NUnit suite three consecutive times and writes one TRX file per attempt under TestResults/run-1, TestResults/run-2 and TestResults/run-3. Check the latest run in the Actions tab and download the test-results artifact to inspect all three TRX files.

## Evidence integrity
Do not claim three successful consecutive runs until the latest workflow after this workflow change is completed with conclusion=success and the three TRX files are present in the artifact.
