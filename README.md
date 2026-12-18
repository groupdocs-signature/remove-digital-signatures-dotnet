# Removing Digital Signatures from Documents in .NET

[![Product Page](https://img.shields.io/badge/Product%20Page-2865E0?style=for-the-badge&logo=appveyor&logoColor=white)](https://products.groupdocs.com/signature/net/)
[![Docs](https://img.shields.io/badge/Docs-2865E0?style=for-the-badge&logo=Hugo&logoColor=white)](https://docs.groupdocs.com/signature/net/)
[![Blog](https://img.shields.io/badge/Blog-2865E0?style=for-the-badge&logo=WordPress&logoColor=white)](https://blog.groupdocs.com/categories/groupdocs.signature-product-family/)
[![Free Support](https://img.shields.io/badge/Free%20Support-2865E0?style=for-the-badge&logo=Discourse&logoColor=white)](https://forum.groupdocs.com/c/signature/13)
[![Temporary License](https://img.shields.io/badge/Temporary%20License-2865E0?style=for-the-badge&logo=rocket&logoColor=white)](https://purchase.groupdocs.com/temp-license/100124)

## About This Repository

Digital signature removal is a GroupDocs.Signature capability for .NET that deletes certificate
signatures from a document - one signer's, or all of them. This repository covers the three
situations a contract workflow runs into: find out who signed, withdraw one party's signature and
keep the other, and reopen a fully signed document so it can be revised and signed again.

It also shows the one place where, per the docs, PDF and the other formats differ, which decides how
a service has to be written.

Four documented methods, run with GroupDocs.Signature 26.12.1 on .NET 10. The names are fictional
and the certificates are self-signed demo certificates.

## The Challenge

A signature is a statement about a document at a moment in time, and sometimes that statement has
to be taken back. A client signs a service agreement and then needs to re-sign it because a clause
changed. An approval is granted on a purchase that is then revised. A fully executed agreement has
to be reopened for a correction, which means the existing signatures - given for the old
content - must come off first.

Doing that by hand means opening the file in a desktop application, removing signatures one at a
time, and hoping the visible signature boxes go with them. Doing it from code means answering two
questions first: who signed, and which of them is being withdrawn.

### What This Repository Shows

Listing signers with their certificate subject, signing time and validity; removing one signature
by matching the certificate subject; removing every signature from a PDF; and removing the
signature from a Word document, where the API behaves differently.

## Prerequisites

- .NET 10 SDK; the project is a console application
- GroupDocs.Signature 26.12.1 from NuGet
- A signed PDF and a signed Word document, both included under `documents/`
- Optional licence: evaluation mode accepts documents of up to 2 pages

## Quick Start

```bash
dotnet run
```

To use a licence, replace `REPLACE_WITH_YOUR_LICENSE_PATH` in the `licensePath` constant
(`ApplyLicense` in `Program.cs`) with the path to your `.lic` file. Without a licence the sample
runs in evaluation mode. Three documents are written to `Result/`, then listed again.

## Repository Structure

```
remove-digital-signatures-dotnet/
|
├── Program.cs                              four methods and Main
├── RemoveDigitalSignatures.csproj          net10.0, GroupDocs.Signature 26.12.1
├── LICENSE                                 MIT
├── .gitignore                              build output, *.lic and Result/
├── .gitattributes                          line endings; PDF kept binary
└── documents/
    ├── service-agreement-signed.pdf        signed by two parties
    └── purchase-approval-signed.docx       signed once
```

### File Overview

- `Program.cs` - `ListDigitalSignatures`, `RemoveSignatureOfSigner`,
  `RemoveAllSignaturesFromPdf`, `RemoveAllSignaturesFromWord`, and a `Main` that runs them in
  order and checks the return values and the counts left: two signers found, the client's
  signature removed with one left, two removed from the PDF and none left, one removed from the
  Word approval and none left.
- `documents/` - the inputs. Outputs go to `Result/`, which is gitignored.

## The Rule That Protects Your Original

```csharp
File.Copy(sourcePath, outputPath, overwrite: true);
using var signature = new Signature(outputPath);
```

`Delete` writes into the document that is open and takes no output path. On a signed agreement
that distinction is not academic: open the original, remove a signature, and the executed copy is
the one that changed.

Removal is not redaction. In a PDF, `Delete` appends the change as an incremental update, so the
earlier revision - with the removed signature - is still inside the file and can be recovered from
it. Use removal to change what the page shows and what a search returns, not to erase data.

## Code Examples

### Reading the signers off a document

```csharp
using var signature = new Signature(path);
List<DigitalSignature> found = signature.Search<DigitalSignature>(new DigitalSearchOptions());
Console.WriteLine($"{Path.GetFileName(path)}: {found.Count} digital signature(s)");
foreach (DigitalSignature digital in found)
{
    Console.WriteLine($"  {digital.Certificate?.Subject}, "
                      + $"signed {digital.SignTime:yyyy-MM-dd HH:mm}, valid: {digital.IsValid}");
}
```

Three fields answer the question. `Certificate.Subject` names the signer, `SignTime` is the
signing moment stored in the document, and `IsValid` reports whether GroupDocs.Signature finds the
signature valid for the document as it is; it is not a decision to trust the certificate. Run it
before a removal to decide what to remove, and after it to confirm what is left.

### Withdraw one signer, keep the other

```csharp
var options = new DigitalSearchOptions { SubjectName = subjectName };
DigitalSignature? signerSignature = signature.Search<DigitalSignature>(options).FirstOrDefault();
if (signerSignature == null)
{
    Console.WriteLine($"Agreement: no signature by {subjectName} found");
    return false;
}

bool removed = signature.Delete(signerSignature);
```

`SubjectName` narrows the search to certificates whose subject contains the given text, ignoring
case, so `"CN=Riley Hart"` finds the client's signature without touching the supplier's. The
sample withdraws that one and the agreement keeps one valid signature.

Removing one signature out of several is supported for PDF documents. That qualifier matters -
see the Word example below.

### Reopen a fully signed PDF

```csharp
var toRemove = new List<BaseSignature>(
    signature.Search<DigitalSignature>(new DigitalSearchOptions()));
DeleteResult result = signature.Delete(toRemove);
Console.WriteLine($"Agreement: {result.Succeeded.Count} signature(s) removed, "
                  + $"{result.Failed.Count} failed -> {outputPath}");
```

Search for every signature, pass the whole list to one `Delete`. `DeleteResult` reports
`Succeeded` and `Failed` per signature. The visible signature boxes on the page go with the
signatures, so the reopened document has no signatures and no signature boxes left in its current
revision.

### Remove the signature from a Word document

```csharp
File.Copy(sourcePath, outputPath, overwrite: true);
using var signature = new Signature(outputPath);

DeleteResult result = signature.Delete(SignatureType.Digital);
```

This is the part that changes the design of a service. The docs say only PDF supports removing one
of several digital signatures; for most other formats they recommend
`Delete(SignatureType.Digital)`, which removes them all at once. The sample's approval carries one
signature. A Word approval that has to be revised loses its signature and is then re-approved.

So, per the docs, a workflow that supports both formats should not promise "withdraw one approver"
for everything it handles. For PDF it can; for a DOCX the documented answer is that the document
goes back to unsigned.

## Which of these do you actually need?

Usually the listing plus one of the removals. The listing is what turns "withdraw the client's
signature" into a certificate subject you can match, and it is the only way to tell afterwards
whether the file carries one signature or none. Between the removals, the format decides before the
use case does.

Per the docs, per-signer withdrawal is for PDF, and for most other formats the recommended call
returns the document to unsigned in one go.

## What the Run Prints

`Main` lists the agreement's signers first, then performs the three removals, then lists each
output. It checks the return values and the counts left: two signatures on the input, the
client's removed with one left, two removed from the reopened agreement with none left, one
removed from the Word approval with none left. A non-zero exit code means one of those did not
hold, which makes the sample usable as a pipeline step rather than as a demonstration.

Reading the before-and-after listings side by side is also the cheapest audit record available:
the first names who had signed and when, the second proves what came off.

## Best Practices

Copy the file before opening it. Removal has no output path and an executed agreement has no spare
copy.

List before you remove. The subject strings in real certificates rarely look the way people expect,
and matching the wrong one on a two-party agreement removes the wrong party's signature.

Keep `SubjectName` specific. It is a case-insensitive contains match, so a short fragment can match
two certificates on a document with several signers.

Treat the PDF and non-PDF paths as different features in your API, not as one function with a flag.
I would rather expose "withdraw signer" only for formats that support it than have it silently mean
"remove everything" for a DOCX.

Verify by listing the written file. A `DeleteResult` describes the call; the count describes the
document.

## Related Resources

* **Removing Digital Signatures in .NET - PDF and Word Compared** - the method-by-method guide:
  [Read the article](https://docs.groupdocs.com/signature/net/use-cases/remove-digital-signatures/)

* **How to Remove Digital Signatures from Documents Using GroupDocs.Signature in .NET** - the same
  build explained end to end:
  [Read the article](https://blog.groupdocs.com/signature/remove-digital-signatures-net/)

* **Delete Digital Signatures from Documents** - the delete API reference:
  [Read the article](https://docs.groupdocs.com/signature/net/delete-digital-signatures-from-documents/)

* **Search for Digital e-Signatures** - the search behind the listing and the subject filter:
  [Read the article](https://docs.groupdocs.com/signature/net/search-for-digital-e-signatures/)

* **Certificate Validity, Digests and Log Levels** - what `IsValid` is actually checking:
  [Read the article](https://docs.groupdocs.com/signature/net/use-cases/certificate-validity-hash-and-logging/)

## Keywords

`remove digital signature`, `delete signature c#`, `groupdocs signature`, `digitalsearchoptions`,
`subjectname`, `signaturetype.digital`, `deleteresult`, `certificate subject`, `signtime`,
`isvalid`, `withdraw signature`, `reopen signed pdf`, `unsign document`, `docx signature removal`,
`pdf signature removal`, `contract workflow`, `basesignature`, `digitalsignature`, `dotnet`,
`document approval`

## Support

For technical support, visit:
- [Free Support Forum](https://forum.groupdocs.com/c/signature/13)
- [Product Documentation](https://docs.groupdocs.com/signature/net/)
- [API Reference](https://reference.groupdocs.com/signature/net/)
- [Get Temporary License](https://purchase.groupdocs.com/temp-license/100124)
