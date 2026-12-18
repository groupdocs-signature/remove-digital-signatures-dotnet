// Topic: Remove digital signatures from documents - list who signed a contract, withdraw one party's signature from a
// PDF and keep the other, reopen a fully signed PDF for changes, and remove the signature from a Word approval form.
// Uses GroupDocs.Signature for .NET. All names, numbers and addresses in this sample are fictional; the certificates
// are self-signed demo certificates.

using GroupDocs.Signature;
using GroupDocs.Signature.Domain;
using GroupDocs.Signature.Options;

namespace Demo.RemoveDigitalSignatures;

internal static class Program
{
    private const string DocsFolder = "documents";
    private const string ResultFolder = "Result";

    private static int Main()
    {
        Directory.CreateDirectory(ResultFolder);
        ApplyLicense();

        string agreement = Path.Combine(DocsFolder, "service-agreement-signed.pdf");
        string approval = Path.Combine(DocsFolder, "purchase-approval-signed.docx");

        foreach (string file in new[] { agreement, approval })
        {
            if (!File.Exists(file))
            {
                Console.Error.WriteLine($"Missing input: {Path.GetFullPath(file)}");
                return 1;
            }
        }

        string withdrawnClient = Path.Combine(ResultFolder, "service-agreement-client-signature-removed.pdf");
        string reopenedAgreement = Path.Combine(ResultFolder, "service-agreement-all-signatures-removed.pdf");
        string reopenedApproval = Path.Combine(ResultFolder, "purchase-approval-signature-removed.docx");

        int signedBy = ListDigitalSignatures(agreement);
        Console.WriteLine();

        bool clientRemoved = RemoveSignatureOfSigner(agreement, withdrawnClient, "CN=Riley Hart");
        int removedFromPdf = RemoveAllSignaturesFromPdf(agreement, reopenedAgreement);
        int removedFromWord = RemoveAllSignaturesFromWord(approval, reopenedApproval);

        Console.WriteLine();
        int leftAfterWithdrawal = ListDigitalSignatures(withdrawnClient);
        int leftOnAgreement = ListDigitalSignatures(reopenedAgreement);
        int leftOnApproval = ListDigitalSignatures(reopenedApproval);

        bool ok = signedBy == 2
                  && clientRemoved && leftAfterWithdrawal == 1
                  && removedFromPdf == 2 && leftOnAgreement == 0
                  && removedFromWord == 1 && leftOnApproval == 0;
        Console.WriteLine();
        Console.WriteLine(ok ? "All digital signatures were removed as expected." : "Unexpected result - check the lines above.");
        return ok ? 0 : 2;
    }

    private static void ApplyLicense()
    {
        // Point this at your .lic file to remove evaluation limits.
        // Get a free temporary licence: https://purchase.groupdocs.com/temporary-license
        const string licensePath = "REPLACE_WITH_YOUR_LICENSE_PATH";
        if (File.Exists(licensePath))
        {
            new License().SetLicense(licensePath);
            Console.WriteLine("[license] applied");
        }
        else
        {
            Console.WriteLine("[license] no licence set - running in evaluation mode");
        }
    }

    /// <summary>
    /// Prints every digital signature in a document - signer, signing time and whether it is valid - and returns
    /// how many there are.
    /// </summary>
    /// <remarks>
    /// <c>Search</c> with <see cref="DigitalSearchOptions"/> returns <see cref="DigitalSignature"/> objects.
    /// <c>Certificate.Subject</c> names the signer, <c>SignTime</c> is the signing time stored in the document and
    /// <c>IsValid</c> is true when the signature still matches the document. Run it before a removal to see who
    /// signed, and after it to confirm what is left.
    /// </remarks>
    private static int ListDigitalSignatures(string path)
    {
        using var signature = new Signature(path);
        List<DigitalSignature> found = signature.Search<DigitalSignature>(new DigitalSearchOptions());
        Console.WriteLine($"{Path.GetFileName(path)}: {found.Count} digital signature(s)");
        foreach (DigitalSignature digital in found)
        {
            Console.WriteLine($"  {digital.Certificate?.Subject}, signed {digital.SignTime:yyyy-MM-dd HH:mm}, valid: {digital.IsValid}");
        }
        return found.Count;
    }

    /// <summary>
    /// Removes the digital signature of one signer from a PDF and keeps the others - here the client's signature on
    /// a service agreement that the client has to sign again.
    /// </summary>
    /// <remarks>
    /// <c>Delete</c> saves the change into the document that was opened, so the agreement is copied to the output
    /// path first. <c>SubjectName</c> on <see cref="DigitalSearchOptions"/> narrows the search to certificates whose
    /// subject contains the given text, case ignored. One found signature goes to <c>Delete</c>, which returns true
    /// when it was removed. Removing one signature out of several is supported for PDF documents.
    /// </remarks>
    private static bool RemoveSignatureOfSigner(string sourcePath, string outputPath, string subjectName)
    {
        File.Copy(sourcePath, outputPath, overwrite: true);
        using var signature = new Signature(outputPath);

        var options = new DigitalSearchOptions { SubjectName = subjectName };
        DigitalSignature? signerSignature = signature.Search<DigitalSignature>(options).FirstOrDefault();
        if (signerSignature == null)
        {
            Console.WriteLine($"Agreement: no signature by {subjectName} found");
            return false;
        }

        bool removed = signature.Delete(signerSignature);
        Console.WriteLine($"Agreement: signature of {signerSignature.Certificate?.Subject} removed: {removed} -> {outputPath}");
        return removed;
    }

    /// <summary>
    /// Removes every digital signature from a PDF, so a fully signed agreement can be changed and sent for signing again.
    /// </summary>
    /// <remarks>
    /// <c>Search</c> collects the signatures of all signers, and the whole list goes to one <c>Delete</c> call.
    /// The returned <see cref="DeleteResult"/> lists the removed signatures in <c>Succeeded</c> and the ones that
    /// could not be removed in <c>Failed</c>. The visible signature boxes on the page go together with the signatures.
    /// </remarks>
    private static int RemoveAllSignaturesFromPdf(string sourcePath, string outputPath)
    {
        File.Copy(sourcePath, outputPath, overwrite: true);
        using var signature = new Signature(outputPath);

        var toRemove = new List<BaseSignature>(signature.Search<DigitalSignature>(new DigitalSearchOptions()));
        DeleteResult result = signature.Delete(toRemove);
        Console.WriteLine($"Agreement: {result.Succeeded.Count} signature(s) removed, {result.Failed.Count} failed -> {outputPath}");
        return result.Succeeded.Count;
    }

    /// <summary>
    /// Removes the digital signature from a Word document - here a purchase approval that has to be revised and approved again.
    /// </summary>
    /// <remarks>
    /// <c>Delete(SignatureType.Digital)</c> removes the digital signatures with no search first. The docs recommend it
    /// for formats other than PDF, where signatures are removed all at once, not one by one. For a PDF with several
    /// signatures, search and delete the list, as <c>RemoveAllSignaturesFromPdf</c> does.
    /// </remarks>
    private static int RemoveAllSignaturesFromWord(string sourcePath, string outputPath)
    {
        File.Copy(sourcePath, outputPath, overwrite: true);
        using var signature = new Signature(outputPath);

        DeleteResult result = signature.Delete(SignatureType.Digital);
        Console.WriteLine($"Approval: {result.Succeeded.Count} signature(s) removed, {result.Failed.Count} failed -> {outputPath}");
        return result.Succeeded.Count;
    }
}
