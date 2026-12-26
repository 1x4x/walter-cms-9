window.projectDialog = (dialog, open) => {
    if (open) {
        dialog.showModal();
        dialog.scrollTop = 0;
    } else {
        dialog.close();
    }
};
