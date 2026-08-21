window.keyVaultLocal = {
    copyText: async function (value) {
        await navigator.clipboard.writeText(value);
    }
};
