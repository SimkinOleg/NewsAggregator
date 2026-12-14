window.newsPreferences = {
    getCategories: function () {
        try {
            return JSON.parse(localStorage.getItem("newsflow.categories") || "[]");
        } catch {
            return [];
        }
    },
    saveCategories: function (categories) {
        localStorage.setItem("newsflow.categories", JSON.stringify(categories || []));
    }
};
